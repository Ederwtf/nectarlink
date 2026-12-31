// Liquid glass: real optical refraction of what is behind the notch, in one Direct3D 11 pass over a blurred
// and a sharp copy of it. Compiled at run time by Windows' own d3dcompiler_47.dll, only once liquid glass is turned on.
//
// The lens (Bend: a surface whose slope follows the square of the depth, Snell's law, and the 50 * sqrt(2) reach) and the falloff of the edge light are
// adapted from LiquidGlassWinUI/Effects/Shaders/LiquidGlass.hlsl, https://github.com/luckyelysia/LiquidGlassWinUI, itself derived from
// https://github.com/iyinchao/liquid-glass-studio. Both are MIT licensed: Copyright (c) 2026 luckyelysia, Copyright (c) 2024 Charles Yin. Their license
// is in NOTICE.md. The smooth union of the pieces (Union), the rim that looks at the spine of the glass instead of straight inward (Rounded) and the lighter
// pass with fewer looks at a smaller copy are adapted from shader/glass.hlsl of BubuOS, https://github.com/Hellomyfriend19/BubuOS, MIT, Copyright (c) 2026
// hellomyfriend19. Two faults of the original are fixed here: the bend is in DIPs, so it keeps its size at every display scale, and it is
// applied in pixels rather than as a share of a padded texture. The two tones, the color split, the edge's line and the passes come from QNotch
// (https://github.com/Somafet/qnotch, MIT, Copyright (c) 2026 Soma Somorjai). Bisel adds the continuous corners, the ears, the darker rim, the raised cards and the dither.
//
// The geometry is data, the look is code: the app sends a list of primitives (Box, Form, Lens), and every pixel asks one distance field made of all of them.
//   1. the shape       distance and normal of one sheet of glass, however many pieces it has
//   2. refraction      how far the backdrop moves along those normals
//   3. dispersion      each color a little further than the one before it
//   4. light           tone, edge light, cards, dither
// A copy of this file in %APPDATA%\Bisel\glass is used in its place, and every save of it shows at once.

cbuffer Frame : register(b0)
{
    float2 Origin;        // the window's top left corner in the source, px
    float2 SourceSize;    // px
    float2 Size;          // the window, px
    float  Dpr;           // pixels per DIP
    float  White;         // 0: the source is sRGB. Otherwise linear scRGB, and this is the value of SDR white in it

    float2 Step;          // blur: one step along the pass, in texture coordinates
    float  Sigma;         // blur: in texels of the pass
    float  Shade;         // 0: dark glass, for white text. 1: light glass, for dark text. In between while one becomes the other

    float  Spread;        // color split, as a share of the bend
    float  Light;         // edge light and shadows, 0 to 1
    float  Dim;           // the tone, 0 to 1
    float  Frost;         // the blur in the body, 0 to 1

    float4 Tone;          // how bright white gets in dark glass, how dark black gets in light glass; dark glass's own light at its top and at its bottom
    float4 Fall;          // both glasses are lit from above: how bright dark glass stays at its top and bottom, then light glass
    float4 Judged;        // left, top, right, bottom of what Bright looks at, px
    float4 Limit;         // x: how bright that has to be

    float4 Scene;         // how many pieces there are, the index of refraction, the tangent of the light's turn at the outline, looks per pixel (Taps)
    float4 Copied;        // x: display pixels per pixel of the copy, on each side

    // One primitive in each place, px. The first is the notch.
    float4 Box[8];        // the middle (x, y), half the width, half the height
    float4 Form[8];       // corner radius, how square the corners are (2: circles), the ears' radius, how far it reaches for the pieces before it (0: not at all)
    float4 Lens[8];       // how deep the lens is, how far the clear edge takes to become the body, the strength of the bend, and 0 for a piece of the sheet
                          // or, for a card on it, how far it is raised (0 to 1)
};

Texture2D    Source : register(t0);
Texture2D    Other  : register(t1);
Texture2D    Wide   : register(t2);
SamplerState Linear : register(s0);

float4 FullScreen(uint id : SV_VertexID) : SV_Position
{
    return float4(id == 1 ? 3 : -1, id == 2 ? -3 : 1, 0, 1);
}

// ---------- the copy ----------

float3 Encode(float3 c)
{
    c = saturate(c);
    return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(abs(c), 1 / 2.4) - 0.055;
}

float3 Behind(float2 at)
{
    float2 p = clamp(floor(at) + Origin, 0, SourceSize - 1);
    float3 c = Source.Load(int3(p, 0)).rgb;
    return White > 0 ? Encode(c / White) : c;
}

// One pixel of the copy. The eco profile keeps a copy of half the size: the mean of what each of its pixels stands for.
float3 Mean(float2 at)
{
    int n = (int)Copied.x;
    float2 from = floor(at) * n;
    float3 sum = 0;
    [loop] for (int y = 0; y < n; y++)
        [loop] for (int x = 0; x < n; x++)
            sum += Behind(from + float2(x, y));
    return sum / (n * n);
}

float4 Copy(float4 at : SV_Position) : SV_Target
{
    return float4(Mean(at.xy), 1);
}

// Draws nothing where the display shows what the last copy (Other) holds, so an occlusion query says whether anything behind the glass changed. The copy
// has 8 bits per color: less than its rounding is no change, a whole step is one.
void Same(float4 at : SV_Position)
{
    float3 d = abs(Mean(at.xy) - Other.Load(int3(at.xy, 0)).rgb);
    if (max(d.r, max(d.g, d.b)) < 0.75 / 255) discard;
}

static const float3 Luma = float3(0.2126, 0.7152, 0.0722);

// How bright a color looks, 0 to 1, on the scale the display encodes its colors in.
float Brightness(float3 c) { return pow(max(dot(pow(abs(c), 2.2), Luma), 1e-9), 1 / 2.2); }

// Draws its one pixel only where what is behind the judged area is bright on average, so an occlusion query answers yes or no and no color comes back.
void Bright(float4 at : SV_Position)
{
    float sum = 0;
    [loop] for (int y = 0; y < 20; y++)
        [loop] for (int x = 0; x < 48; x++)
            sum += Brightness(Behind(lerp(Judged.xy, Judged.zw, float2(x + 0.5, y + 0.5) / float2(48, 20))));
    if (sum < Limit.x * 48 * 20) discard;
}

// ---------- the two glasses ----------

// 1 at `most`, and close to v where v is well under it.
float Bounded(float v, float most)
{
    float f = v * v * v * v, m = most * most * most * most;
    return v / pow(1 + f * (1 / m - 1), 0.25);
}

// Dark glass: what is behind with its hue, and its brightness bounded by `white`. Only what is brighter than that changes much.
float3 Dark(float3 c, float white)
{
    float l = Brightness(c);
    return c * (Bounded(l, white) / max(l, 1e-4));
}

// Light glass, the other way round: no darker than `black`. What is behind is first made brighter in its own hue, as far as that goes, so a deep color becomes a clear
// tint and not gray; white light does the rest. White stays white.
float3 Lit(float3 c, float black)
{
    float3 light = pow(abs(c), 2.2);
    float l = Brightness(c), f = 1 - Bounded(1 - l, 1 - black), to = pow(f, 2.2), from = dot(light, Luma);
    float gain = clamp(min(to / max(from, 1e-4), 1 / max(max(light.r, max(light.g, light.b)), 1e-4)), 1, 10);
    light *= gain;
    from *= gain;
    return pow(abs(lerp(light, 1, saturate((to - from) / max(1 - from, 1e-4)))), 1 / 2.2);
}

float3 Toned(float3 c) { return lerp(c, lerp(Dark(c, Tone.x), Lit(c, Tone.y), Shade), Dim); }

// ---------- the blur ----------

// The first half-size copy already has the glass's tone: where two colors meet, the blur then goes from one tone to the other and makes no third, darker one.
float4 First(float4 at : SV_Position) : SV_Target
{
    return float4(Toned(Source.SampleLevel(Linear, at.xy * Step, 0).rgb), 1);
}

float4 Half(float4 at : SV_Position) : SV_Target
{
    return Source.SampleLevel(Linear, at.xy * Step, 0);
}

// Pairs of texels in one sample each, at their weighted middle.
float4 Blur(float4 at : SV_Position) : SV_Target
{
    float w, h;
    Source.GetDimensions(w, h);
    float2 uv = at.xy / float2(w, h);
    float k = -0.5 / max(Sigma * Sigma, 1e-4);
    float4 sum = Source.SampleLevel(Linear, uv, 0);
    float all = 1;
    int reach = (int)ceil(Sigma * 3);
    [loop] for (int i = 1; i <= reach; i += 2)
    {
        float a = exp(k * i * i), b = exp(k * (i + 1) * (i + 1)), both = a + b;
        float2 o = Step * (i + b / both);
        sum += both * (Source.SampleLevel(Linear, uv + o, 0) + Source.SampleLevel(Linear, uv - o, 0));
        all += 2 * both;
    }
    return sum / all;
}

// ---------- 1. the shape: one distance field for every piece ----------

struct Sheet
{
    float  inside;    // px from the outline, positive inside
    float2 normal;    // outward, of length 1; shorter where two pieces pull in different directions, so the lens is calm where they meet
    float2 aim;       // where the edge looks for its backdrop: inward
    float4 lens;      // as in Lens
    float2 span;      // top and bottom of the piece
};

// A box with continuous corners, |x|^power + |y|^power = r^power; 2 is a circle. Theme/Contour.cs draws the same outline, Theme/Liquid/LiquidField.cs has the same
// numbers for the processor.
void Rounded(float2 q, float2 half_, float radius, float power, out float inside, out float2 normal)
{
    float r = min(radius, min(half_.x, half_.y));
    float2 c = abs(q) - half_ + r, side = float2(q.x < 0 ? -1 : 1, q.y < 0 ? -1 : 1);
    if (c.x > 0 && c.y > 0)
    {
        float2 e = pow(c / r, power);
        float far = pow(e.x + e.y, 1 / power);
        float2 slope = pow(max(c / (r * far), 1e-4), power - 1);
        inside = r * (1 - far) / length(slope);
        normal = side * normalize(slope);
        return;
    }
    inside = r - max(max(c.x, c.y), 0) - min(max(c.x, c.y), 0);
    normal = side * (c.x > c.y ? float2(1, 0) : float2(0, 1));
}

// One primitive: the box, and for one that hangs from the window's upper edge the two concave ears that lead into it.
Sheet Piece(float2 p, int i)
{
    float4 box = Box[i], form = Form[i], lens = Lens[i];
    float2 q = p - box.xy;
    Sheet s;
    s.lens = lens;
    s.span = float2(max(box.y - box.w, 0), box.y + box.w);
    Rounded(q, box.zw, form.x, form.y, s.inside, s.normal);

    // The edge is a reflection. Close to it the glass looks at its spine, the box as far inside as the edge can see, and not straight inward: around a corner
    // every point then looks at the same spot, and what one side shows runs on around the corner.
    float2 spine = max(box.zw - max(lens.z * Scene.z, form.x), 0), to = clamp(q, -spine, spine) - q;
    float far = length(to), d = s.inside / Dpr;
    s.aim = lerp(-s.normal, to / max(far, 0.5), exp(-d * d / 98) * step(0.5, far));

    float ear = form.z;
    if (ear <= 0 || p.y >= ear) return s;
    float side = q.x < 0 ? -1 : 1;
    float2 v = float2(q.x * side - box.z - ear, p.y - ear); // from the middle of the ear's circle
    float from = max(length(v), 1e-3), inside = v.x < 0 ? from - ear : -length(float2(v.x, p.y));
    if (inside > s.span.y - p.y) return s; // nearer to the lower edge
    s.inside = inside;
    s.normal = v.x < 0 ? float2(-v.x * side, -v.y) / from : float2(side, 0);
    s.aim = -s.normal;
    return s;
}

// The smooth union (a polynomial smooth minimum of the distances). Pieces further apart than `reach` do not know of each other; closer, they lean toward each
// other, touch, and are one sheet. Normals, lens and light blend by the same shares, so nothing shows where one piece ends and the other begins.
Sheet Union(Sheet a, Sheet b, float reach)
{
    float ahead = a.inside - b.inside, h = saturate(1 - abs(ahead) / max(reach, 1e-3)), share = ahead >= 0 ? h / 2 : 1 - h / 2;
    Sheet s;
    s.inside = max(a.inside, b.inside) + h * h * reach / 4;
    s.normal = lerp(a.normal, b.normal, share);
    s.aim = lerp(a.aim, b.aim, share);
    s.lens = lerp(a.lens, b.lens, share);
    s.span = lerp(a.span, b.span, share);
    return s;
}

// All pieces of the sheet, or all cards on it.
Sheet Field(float2 p, bool cards)
{
    Sheet s;
    s.inside = -1e5;
    s.normal = s.aim = s.span = 0;
    s.lens = 0;
    [loop] for (int i = 0; i < (int)Scene.x; i++)
        if ((Lens[i].w > 0) == cards) s = Union(s, Piece(p, i), Form[i].w);
    return s;
}

// ---------- 2. refraction ----------

// How far toward the middle the backdrop seen at a depth really is, px.
float Bend(float inside, float depth, float ior, float strength)
{
    float x = saturate(1 - inside / max(depth, 1e-3));
    x *= x;
    return strength * tan(asin(x) - asin(x / ior));
}

// The share of the way from the outline to the body that is left: 1 at the outline, 0 from `width` on, where it ends without an edge.
float Near(float inside, float width)
{
    float x = saturate(1 - inside / max(width, 1e-3));
    return x * x;
}

// The light on an edge whose outward normal is n: strongest toward the lower right, and less so toward the upper left.
float Glint(float2 n)
{
    float facing = dot(n, normalize(float2(0.62, 0.78)));
    return pow(abs(facing), 4) * (facing > 0 ? 0.8 : 1);
}

// ---------- the glass ----------

float4 Glass(float4 at : SV_Position) : SV_Target
{
    float2 p = at.xy;
    Sheet s = Field(p, false);

    // Outside the notch there is a soft shadow, a little lower than the glass, and nothing else. Light glass needs more of it: on a white page it is the outline.
    // Between two pieces that lean toward each other the distance grows slower than a pixel per pixel; without that, their edge would be soft there.
    float cover = saturate(s.inside / max(length(s.normal), 0.4) + 0.5);
    float out_ = max(0, -Field(p - float2(0, 1.5 * Dpr), false).inside) / Dpr;
    float shadow = Light * lerp(0.18, 0.24, Shade) * exp(-out_ * out_ / 14) * step(-9.5, s.inside / Dpr);
    if (cover <= 0) return float4(0, 0, 0, shadow);

    float4 lens = s.lens;
    float inside = max(s.inside, 0);
    float down = saturate((p.y - s.span.x) / max(s.span.y - s.span.x, 1));
    // Snell's law at a surface that curves down to the outline: the backdrop moves along the normal, most at the edge and not at all further in than the lens is deep.
    float2 moved = s.aim * Bend(inside, lens.x, Scene.y, lens.z);
    // A raised card has a small lens of its own in the same sheet. It is no second glass: nothing is blurred or toned twice.
    Sheet card = Field(p, true);
    float raised = card.lens.w * saturate(card.inside + 0.5);
    moved += card.aim * Bend(max(card.inside, 0), card.lens.x, Scene.y, card.lens.z) * raised;
    float soft = (1 - Near(inside, lens.y)) * Frost;       // clear at the outline, the body further in

    // ---------- 3. dispersion ----------
    // Glass bends blue more than red: every tap has a hue, and a bend that is longer or shorter by it (Spread). Near an edge the bend also squeezes many pixels behind
    // into one, so the same taps are spread over the whole pixel.
    int Taps = (int)Scene.w;
    float2 acrossX = clamp(ddx(moved), -12, 12), acrossY = clamp(ddy(moved), -12, 12);
    float3 sum = 0, weight = 0;
    [loop] for (int t = 0; t < Taps; t++)
    {
        float hue = t / (Taps - 1.0);
        float2 part = float2(((t * 5) % Taps + 0.5) / Taps - 0.5, ((t * 7 + 3) % Taps + 0.5) / Taps - 0.5) * 1.2;
        float3 w = saturate(float3(1.5 - 3 * hue, 1.5 - abs(3 * hue - 1.5) * 1.2, 3 * hue - 1.5));
        w = lerp(1, w, saturate(Spread * 1000));
        float2 from = p + part + moved * (1 + Spread * (2 * hue - 1)) + acrossX * part.x + acrossY * part.y;
        sum += w * Source.SampleLevel(Linear, from / Size, 0).rgb;
        weight += w;
    }
    float3 sharp = Toned(sum / weight);
    float2 straight = (p + moved) / Size;
    float3 half_ = Other.SampleLevel(Linear, straight, 0).rgb, wide = Wide.SampleLevel(Linear, straight, 0).rgb;
    float3 c = soft < 0.5 ? lerp(sharp, half_, smoothstep(0, 1, soft * 2)) : lerp(half_, wide, smoothstep(0, 1, soft * 2 - 1));

    // ---------- 4. light ----------
    // Dark glass has a light of its own, where little comes through, so it shows over black; by the triangle inequality of the luminance norm the sum never passes Tone.x.
    // The blur can make two strong colors into one a little darker than both, so light glass is lifted once more where it has to be. Both are lit from above, so a plain
    // page behind gives no flat plate. The tone is the same from edge to edge.
    float l = Brightness(c), from_ = pow(l, 2.2);
    float3 dark = (c + lerp(Tone.z, Tone.w, down) * saturate(1 - l / Tone.x)) * lerp(Fall.x, Fall.y, down);
    float3 lit = pow(abs(lerp(pow(abs(c), 2.2), 1, saturate((pow(Tone.y, 2.2) - from_) / max(1 - from_, 1e-4)))), 1 / 2.2) * lerp(Fall.z, Fall.w, down);
    c = lerp(c, lerp(dark, lit, Shade), Dim);

    // The edge: a line of light a little over one DIP wide, brightest where the light comes from and opposite, gone within three. On light glass a thin shade inside it
    // gives the line something to stand out from. Where the pieces pull against each other there is no edge, so nothing for light to catch on.
    float edge = length(s.normal), lights = smoothstep(0.25, 0.75, edge);
    float depth = inside / max(edge, 0.4) / Dpr, glint = Glint(s.normal / max(edge, 1e-3)) * lights;
    float line_ = saturate(1.5 - depth) * lights, fall = pow(saturate(1 - depth / 3.5), 2) * lights;
    float shade = Shade * Light * 0.10 * saturate(depth - 0.5) * pow(saturate(1 - (depth - 1.5) / 4), 2);
    float light = lerp(line_ * (0.30 + 0.55 * glint) + fall * (0.04 + 0.12 * glint), line_ * (0.75 + 0.25 * glint), Shade);
    c *= 1 - shade;
    // Dark glass gets darker toward its outline, as thick glass does, which sets it off from a page of the same brightness.
    c *= 1 - (1 - Shade) * Light * 0.22 * pow(saturate(1 - (depth - 1) / 9), 2) * saturate(depth);
    c = lerp(c, 1, Light * saturate(light));
    // A raised card: a thin lip of the same light, brightest on top, and a faint shade just outside it.
    float lip = card.inside / Dpr, up = 0.5 - 0.5 * card.normal.y / max(length(card.normal), 1e-3);
    c *= 1 - Light * card.lens.w * 0.08 * exp(-lip * lip / 10) * step(lip, 0);
    c = lerp(c, 1, Light * raised * saturate(1.5 - lip) * lerp(0.05, lerp(0.22, 0.55, Shade), up * up));
    // Less than one step of the display's colors, different in each pixel: a wide soft gradient shows no bands.
    c += (frac(52.9829189 * frac(dot(floor(p), float2(0.06711056, 0.00583715)))) - 0.5) / 255;
    return float4(saturate(c) * cover, cover + (1 - cover) * shadow);
}
