using System.Numerics;

namespace Bisel.Theme.Liquid;

/// <summary>
/// Draws the liquid glass: from a texture of the display into any target, on the graphics card only. It copies the part behind the glass, blurs two
/// smaller copies of it, then bends, splits, tones and lights it in one pass (LiquidGlass.hlsl). It knows nothing of windows or screen capture, so the
/// checks run this very code on pictures they made up. No method gives pixels back to the processor.
/// </summary>
internal sealed unsafe class LiquidRenderer : IDisposable
{
    readonly Direct3D _d3d;
    readonly ComPointer _constants, _sampler, _rasterizer, _occlusion;
    ComPointer _vertex = null!, _copy = null!, _same = null!, _bright = null!, _first = null!, _half = null!, _blur = null!, _glass = null!;
    int _code;
    readonly Layer[] _layers = new Layer[5]; // the copy, half and its blur's other side, quarter and its blur's other side
    int _width, _height, _coarse;

    sealed record Layer(ComPointer Texture, ComPointer View, ComPointer Target, int Width, int Height) : IDisposable
    {
        public void Dispose() { Target.Dispose(); View.Dispose(); Texture.Dispose(); }
    }

    public LiquidRenderer(Direct3D d3d)
    {
        _d3d = d3d;
        Refresh();
        _constants = d3d.CreateConstants(sizeof(LiquidConstants));
        (_sampler, _rasterizer, _occlusion) = (d3d.CreateSampler(), d3d.CreateRasterizer(), d3d.CreateOcclusion());
    }

    /// <summary>Takes the newest shader (<see cref="LiquidCode"/>), if it is another one than the last. The old one goes only once the new one is there.</summary>
    /// <returns>It is another one now: what was drawn is out of date.</returns>
    public bool Refresh()
    {
        var (code, version) = LiquidCode.Current;
        if (_code == version) return false;
        var made = new List<ComPointer>(8);
        try { for (var i = 0; i < code.Length; i++) made.Add(i == 0 ? _d3d.CreateVertexShader(code[i]) : _d3d.CreatePixelShader(code[i])); }
        catch { foreach (var m in made) m.Dispose(); throw; }
        FreeShaders();
        (_vertex, _copy, _same, _bright, _first, _half, _blur, _glass) = (made[0], made[1], made[2], made[3], made[4], made[5], made[6], made[7]);
        _code = version;
        return true;
    }

    void FreeShaders() { foreach (var c in new[] { _glass, _blur, _half, _first, _bright, _same, _copy, _vertex }) c?.Dispose(); }

    /// <summary>Nothing will be drawn for a while: the pictures in graphics memory go, and come back with the next <see cref="Draw"/>.</summary>
    public void Rest() => FreeLayers();

    /// <summary>Draws one picture of <paramref name="scene"/> into <paramref name="target"/>, which has the scene's size.</summary>
    /// <param name="source">The display, as a shader view.</param>
    /// <param name="white">0 when the source is sRGB; SDR white's value when it is linear scRGB (an HDR display).</param>
    /// <param name="shade">0 is dark glass, 1 light glass; in between while one becomes the other.</param>
    public void Draw(LiquidFrame scene, LiquidLook look, ComPointer source, int sourceWidth, int sourceHeight, float white, float shade, ComPointer target)
    {
        Fit(scene.Width, scene.Height, look.Coarse);
        float s = (float)scene.Scale;
        var n = _coarse;
        var c = new LiquidConstants
        {
            Origin = new(scene.Left, scene.Top), SourceSize = new(sourceWidth, sourceHeight), Size = new(_width, _height), Dpr = s, White = white,
            Shade = shade, Spread = (float)look.Spread, Light = (float)look.Light, Dim = (float)look.Dim, Frost = (float)look.Frost,
            Tone = new((float)look.White, LiquidOptics.LightBlack, LiquidOptics.GlowTop, LiquidOptics.GlowBottom),
            Fall = new(LiquidOptics.DarkTop, LiquidOptics.DarkBottom, LiquidOptics.LightTop, LiquidOptics.LightBottom),
        };
        var pieces = scene.Pieces.All;
        c.Scene = new(pieces.Length, (float)look.Ior, (float)LiquidOptics.Turn(look.Ior), look.Taps);
        c.Copied = new(n, 0, 0, 0);
        for (var i = 0; i < pieces.Length; i++) (c.Box[i], c.Form[i], c.Lens[i]) = Pack(pieces[i]);

        var region = scene.Region();
        var around = scene.Sampled(look);
        _d3d.Prepare(_vertex, _constants, _sampler, _rasterizer);
        Layer full = _layers[0], half = _layers[1], halfB = _layers[2], quarter = _layers[3], quarterB = _layers[4];

        void Pass(ComPointer shader, Layer to, Area area, ComPointer from)
        {
            _d3d.Update(_constants, c);
            _d3d.Draw(shader, to.Target, to.Width, to.Height, area, from);
        }
        void Blur(Layer a, Layer b, Area area, double sigma)
        {
            c.Sigma = (float)sigma;
            c.Step = new(1f / a.Width, 0); Pass(_blur, b, area, a.View);
            c.Step = new(0, 1f / a.Height); Pass(_blur, a, area, b.View);
        }
        Pass(_copy, full, around.Over(n), source);
        // A third of the blur on the half-size copy, the rest on the quarter-size one: sigmas add up as squares.
        double first = look.Blur / 3, rest = Math.Sqrt(look.Blur * look.Blur - first * first);
        c.Step = new(1f / half.Width, 1f / half.Height); Pass(_first, half, around.Over(2 * n), full.View);
        Blur(half, halfB, around.Over(2 * n), first * s / (2 * n));
        c.Step = new(1f / quarter.Width, 1f / quarter.Height); Pass(_half, quarter, around.Over(4 * n), half.View);
        Blur(quarter, quarterB, around.Over(4 * n), rest * s / (4 * n));

        _d3d.Update(_constants, c);
        _d3d.Clear(target);
        _d3d.Draw(_glass, target, scene.Width, scene.Height, region, full.View, half.View, quarter.View);
        _d3d.Unbind();
    }

    /// <summary>Whether the display looks different now from what the glass was last drawn from, anywhere the glass looks. The graphics card compares them and
    /// answers yes or no; that answer is all that comes back. Without it every picture this window puts on the display would ask for the next one, forever.
    /// It compares with the copy the last <see cref="Draw"/> made, not with the picture before this one, so nothing is missed over pictures nobody compared.</summary>
    /// <param name="scene">The one that was last drawn, with the same <paramref name="look"/>.</param>
    public bool Changed(LiquidFrame scene, LiquidLook look, ComPointer source, int sourceWidth, int sourceHeight, float white)
    {
        var area = scene.Sampled(look);
        if (_layers[0] is not { } drawn || _coarse != look.Coarse || area.Right > _width || area.Bottom > _height) return true;
        return Ask(_same, new() { Origin = new(scene.Left, scene.Top), SourceSize = new(sourceWidth, sourceHeight), White = white, Copied = new(_coarse, 0, 0, 0) }, drawn.Width, drawn.Height, area.Over(_coarse), source, drawn.View)
            ?? true; // a busy graphics card: draw rather than show an old picture
    }

    /// <summary>Whether the display is at least <paramref name="limit"/> bright on average where <see cref="LiquidFrame.Judge"/> says (0 to 1). The graphics card works it
    /// out and answers yes or no; that answer is all that comes back. Null: it was too busy to say.</summary>
    public bool? IsBright(LiquidFrame scene, float limit, ComPointer source, int sourceWidth, int sourceHeight, float white)
    {
        var at = scene.Judge();
        if (at.IsEmpty) return null;
        return Ask(_bright, new()
        {
            Origin = new(scene.Left, scene.Top), SourceSize = new(sourceWidth, sourceHeight), White = white,
            Judged = new((float)at.Left, (float)at.Top, (float)at.Right, (float)at.Bottom), Limit = new(limit, 0, 0, 0),
        }, 1, 1, new(0, 0, 1, 1), source);
    }

    /// <summary>Draws into nothing and asks whether any pixel would have been touched. Null: no answer in time.</summary>
    bool? Ask(ComPointer shader, in LiquidConstants constants, int width, int height, Area area, ComPointer t0, ComPointer? t1 = null)
    {
        _d3d.Prepare(_vertex, _constants, _sampler, _rasterizer);
        _d3d.Update(_constants, constants);
        _d3d.Begin(_occlusion);
        _d3d.Draw(shader, null, width, height, area, t0, t1);
        _d3d.End(_occlusion);
        _d3d.Unbind();
        _d3d.Flush();
        for (var i = 0; i < 200; i++)
        {
            if (_d3d.Answer(_occlusion) is { } any) return any;
            if (i < 20) Thread.Yield(); else Thread.Sleep(1);
        }
        return null;
    }

    static (Vector4 Box, Vector4 Form, Vector4 Lens) Pack(LiquidShape s) =>
        (new((float)(s.Box.Left + s.Box.Width / 2), (float)(s.Box.Top + s.Box.Height / 2), (float)(s.Box.Width / 2), (float)(s.Box.Height / 2)),
            new((float)s.Radius, (float)s.Power, (float)s.Ear, (float)s.Join), new((float)s.Depth, (float)s.Rim, (float)s.Bend, (float)s.Raised));

    /// <summary>A length that the smallest copy, an eighth, still divides.</summary>
    internal static int Whole(int length) => (length + 7) / 8 * 8;

    /// <summary>Copies a whole number of eighths: every copy's texels line up, and texture coordinates are shares of the texture's real size.</summary>
    void Fit(int width, int height, int coarse)
    {
        int w = Whole(width), h = Whole(height);
        if (_width == w && _height == h && _coarse == coarse) return;
        FreeLayers();
        (_width, _height, _coarse) = (w, h, coarse);
        for (var i = 0; i < _layers.Length; i++)
        {
            var by = (i == 0 ? 1 : i < 3 ? 2 : 4) * coarse;
            var t = _d3d.CreateTexture(w / by, h / by, Direct3D.Bgra8);
            _layers[i] = new(t, _d3d.CreateView(t), _d3d.CreateTarget(t), w / by, h / by);
        }
    }

    void FreeLayers()
    {
        for (var i = 0; i < _layers.Length; i++) { _layers[i]?.Dispose(); _layers[i] = null!; }
        _width = _height = 0;
    }

    public void Dispose()
    {
        FreeLayers();
        FreeShaders();
        foreach (var c in new[] { _occlusion, _rasterizer, _sampler, _constants }) c.Dispose();
    }
}
