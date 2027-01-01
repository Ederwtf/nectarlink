using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>The real shader on the real Direct3D, drawn from a made-up display into a texture whose pixels the checks may read. The app itself has no way to do that.</summary>
sealed unsafe class Glass : IDisposable
{
    public readonly Direct3D D3D = Device();
    public readonly LiquidRenderer Renderer;
    ComPointer? _display, _view;
    int _width, _height;

    public Glass() => Renderer = new LiquidRenderer(D3D);

    static Direct3D Device()
    {
        try { return new Direct3D(); } catch (COMException) { return new Direct3D(software: true); }
    }

    public (ComPointer View, int Width, int Height) Display => (_view!, _width, _height);

    /// <summary>Puts a picture on the made-up display.</summary>
    public void Show(int width, int height, Func<int, int, Vector3> color)
    {
        var pixels = new uint[width * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var c = Vector3.Clamp(color(x, y), Vector3.Zero, Vector3.One) * 255;
                pixels[y * width + x] = 0xFF000000 | (uint)MathF.Round(c.X) << 16 | (uint)MathF.Round(c.Y) << 8 | (uint)MathF.Round(c.Z);
            }
        _view?.Dispose();
        _display?.Dispose();
        (_width, _height) = (width, height);
        fixed (uint* p = pixels) _display = D3D.CreateTexture(width, height, Direct3D.Bgra8, target: false, p, width * 4);
        _view = D3D.CreateView(_display);
    }

    /// <summary>Draws a scene: premultiplied blue, green, red and alpha, a byte each.</summary>
    public Picture Draw(LiquidFrame frame, float shade = 0)
    {
        using var texture = D3D.CreateTexture(frame.Width, frame.Height, Direct3D.Bgra8);
        using (var target = D3D.CreateTarget(texture)) Renderer.Draw(frame, frame.Look, _view!, _width, _height, 0, shade, target);
        return Read(texture, frame.Width, frame.Height);
    }

    public Picture Read(ComPointer texture, int width, int height)
    {
        var desc = Direct3D.Describe(texture);
        (desc.Usage, desc.BindFlags, desc.CpuAccess) = (3 /* staging */, 0, 0x20000 /* read */);
        nint p;
        Direct3D.Check(((delegate* unmanaged[Stdcall]<nint, TextureDesc*, void*, nint*, int>)D3D.Device[5])(D3D.Device.Ptr, &desc, null, &p));
        using var staging = new ComPointer(p);
        var context = D3D.Context;
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, void>)context[47])(context.Ptr, staging.Ptr, texture.Ptr);
        Mapped at;
        Direct3D.Check(((delegate* unmanaged[Stdcall]<nint, nint, uint, uint, uint, Mapped*, int>)context[14])(context.Ptr, staging.Ptr, 0, 1, 0, &at));
        var data = new byte[width * height * 4];
        for (var y = 0; y < height; y++) Marshal.Copy(at.Data + y * (nint)at.Pitch, data, y * width * 4, width * 4);
        ((delegate* unmanaged[Stdcall]<nint, nint, uint, void>)context[15])(context.Ptr, staging.Ptr, 0);
        return new(data, width, height);
    }

    [StructLayout(LayoutKind.Sequential)] struct Mapped { public nint Data; public uint Pitch, Depth; }

    /// <summary>How many hold on to the device: everything made with it does. The same number before and after means nothing was left behind.</summary>
    public int Holders()
    {
        D3D.Unbind();
        D3D.Flush();
        Marshal.AddRef(D3D.Device.Ptr);
        return Marshal.Release(D3D.Device.Ptr);
    }

    public void Dispose()
    {
        Renderer.Dispose();
        _view?.Dispose();
        _display?.Dispose();
        D3D.Dispose();
    }
}

/// <summary>What was drawn.</summary>
sealed record Picture(byte[] Data, int Width, int Height)
{
    public (Vector3 Color, float Alpha) this[int x, int y]
    {
        get { var i = (y * Width + x) * 4; return (new Vector3(Data[i + 2], Data[i + 1], Data[i]) / 255, Data[i + 3] / 255f); }
    }

    /// <summary>Over the made-up display, as the user would see it.</summary>
    public void Save(string name, Func<int, int, Vector3> behind)
    {
        if (Runner.Pictures is not { } folder) return;
        var all = new byte[Data.Length];
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var (c, a) = this[x, y];
                var seen = Vector3.Clamp(c + behind(x, y) * (1 - a), Vector3.Zero, Vector3.One) * 255;
                var i = (y * Width + x) * 4;
                (all[i], all[i + 1], all[i + 2], all[i + 3]) = ((byte)seen.Z, (byte)seen.Y, (byte)seen.X, 255);
            }
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, all, Width * 4)) } };
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        png.Save(file);
    }
}

/// <summary>Scenes as the notch makes them.</summary>
static class Scenes
{
    public const int W = 780, H = 440;

    /// <summary>A display with everything a lens has to deal with: strong colors, straight lines, small text-like marks and a bright window.</summary>
    public static Vector3 Desk(int x, int y)
    {
        var sky = Vector3.Lerp(new(0.98f, 0.52f, 0.30f), new(0.20f, 0.18f, 0.62f), Math.Clamp((x + y * 1.4f) / 1300f, 0, 1));
        sky = Vector3.Lerp(sky, new(0.10f, 0.72f, 0.70f), 0.5f + 0.5f * MathF.Sin(x * 0.011f - y * 0.017f)) ;
        if (x is > 90 and < 420 && y is > 60 and < 330)
        {
            if (y < 84) return new(0.90f, 0.90f, 0.92f);
            if (x < 180) return new(0.86f, 0.87f, 0.90f);
            return (y / 7) % 3 == 0 && x > 196 && x < 400 - y % 5 * 18 ? new(0.25f, 0.26f, 0.30f) : new(0.98f, 0.98f, 0.99f);
        }
        if ((x / 40 + y / 40) % 2 == 0 && x > 520) return Vector3.Lerp(sky, Vector3.One, 0.35f);
        return sky;
    }

    static readonly Rect PillBox = new((W - 200) / 2.0, 0, 200, 36);

    /// <summary>The pill with a drop at <paramref name="drop"/> (0: inside it, 1: at rest beside it), as NotchWindow.Paint places them.</summary>
    public static (Contour Pill, Contour? Drop, double Join) Pill(double? drop, bool island = false)
    {
        var box = PillBox;
        if (island) box.Y = 6;
        var pill = island ? new Contour(box, 18, 0) : new Contour(box, 14, 7);
        if (drop is not { } at) return (pill, null, 0);
        double size = 30 * Math.Min(1.06, 0.4 + 0.6 * at), x = box.Right + (-16 + 37 * at), y = box.Top + 18;
        var t = Math.Clamp((at - 0.55) / 0.4, 0, 1);
        return (pill, new Contour(new Rect(x - size / 2, y - size / 2, size, size), size / 2, 0), 16 - 11 * t * t * (3 - 2 * t));
    }

    public static LiquidFrame Frame(LiquidLook look, double scale, params LiquidShape[] pieces) =>
        new(0, 0, (int)(W * scale), (int)(H * scale), scale, new LiquidPieces(pieces)) { Look = look };

    public static LiquidFrame Collapsed(LiquidLook look, double? drop, double scale = 1, bool island = false)
    {
        var (pill, beside, join) = Pill(drop, island);
        return beside is { } d ? Frame(look, scale, LiquidOptics.Shape(pill, scale, look), LiquidOptics.Shape(d, scale, look, join)) : Frame(look, scale, LiquidOptics.Shape(pill, scale, look));
    }

    public static readonly Contour Panel = new(new Rect(30, 0, 720, 380), 36, 14);
    /// <summary>The notch on its way from the pill (0) to the panel (1).</summary>
    public static Contour Opening(double t)
    {
        double At(double from, double to) => from + (to - from) * t;
        var width = At(PillBox.Width, Panel.Box.Width);
        return new(new Rect((W - width) / 2, 0, width, At(PillBox.Height, Panel.Box.Height)), At(14, 36), At(7, 14));
    }

    /// <summary>Where Home puts NectarLink's card.</summary>
    public static readonly Rect Card = new(514, 58, 224, 148);

    public static LiquidFrame Open(LiquidLook look, double raised = 1, double scale = 1) => Frame(look, scale, LiquidOptics.Shape(Panel, scale, look), LiquidOptics.Card(Card, 24, raised, scale, look));
}
