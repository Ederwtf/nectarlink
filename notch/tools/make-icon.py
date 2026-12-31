#!/usr/bin/env python3
"""Draws Bisel's icon: src/Bisel/Assets/AppIcon.ico (all sizes) and AppIcon.png (256).

    python3 tools/make-icon.py [preview.png]

A screen in one blue with the notch hanging from its top edge: black where it leaves the edge, glass at its end. Every size is drawn on its own, eight times too large,
so the notch stays readable at 16 pixels, where it is bigger and has no light. Needs Pillow and numpy.
"""
import io
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

OUT = Path(__file__).resolve().parent.parent / "src/Bisel/Assets"
SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)
OVER = 8


def corner(x, y, r, power):
    """Distance-like value of a continuous corner: under 1 inside."""
    return (np.clip(x / r, 0, None) ** power + np.clip(y / r, 0, None) ** power) ** (1 / power)


def box(xx, yy, l, t, r, b, radius, power=3.2):
    cx, cy = (l + r) / 2, (t + b) / 2
    dx, dy = np.abs(xx - cx) - ((r - l) / 2 - radius), np.abs(yy - cy) - ((b - t) / 2 - radius)
    return corner(dx, dy, radius, power) <= 1


def lerp(a, b, t):
    return a + (b - a) * t[..., None]


def draw(size):
    n = size * OVER
    yy, xx = (np.mgrid[0:n, 0:n] + 0.5) / n
    small = size < 40
    edge = 0.0 if size < 24 else 0.03
    rgb = np.zeros((n, n, 3))
    tile = box(xx, yy, edge, edge, 1 - edge, 1 - edge, 0.24 if not small else 0.22)
    # The screen: one blue, lit from above.
    t = np.clip((yy - edge) / (1 - 2 * edge) * 0.86 + (xx - 0.5) * 0.14 + 0.07, 0, 1)
    top, foot = np.array([142, 197, 255.0]), np.array([28, 92, 226.0])
    rgb[:] = lerp(top, foot, t)
    # The notch: wide, from the very edge, with ears that flow into it.
    half, bottom, radius, ear = (0.30, 0.44, 0.14, 0.05) if small else (0.285, 0.44, 0.145, 0.06)
    body = box(xx, yy, 0.5 - half, -0.5, 0.5 + half, bottom, radius, 2.7)
    d = np.abs(xx - 0.5) - half
    ears = (d >= 0) & (d <= ear) & (yy <= edge + ear) & ((d - ear) ** 2 + (yy - edge - ear) ** 2 >= ear ** 2)
    notch = (body | ears) & tile
    # Black melts into glass on the way down.
    m = np.clip((yy - edge - 0.14) / (bottom - edge - 0.14), 0, 1)
    m = m * m * (3 - 2 * m)
    ink, glass = np.array([6, 7, 10.0]), np.array([58, 118, 224.0])
    amount = m * (0.35 if small else 0.8)
    rgb[notch] = lerp(np.broadcast_to(ink, rgb.shape), np.broadcast_to(glass, rgb.shape), amount)[notch]
    img = Image.fromarray(np.dstack([rgb, tile * 255.0]).clip(0, 255).astype("uint8"), "RGBA")
    if not small:
        # Its shadow on the screen, and the bright line glass has along its lower edge.
        mask = Image.fromarray((notch * 255).astype("uint8"))
        soft = mask.filter(ImageFilter.GaussianBlur(n * 0.028))
        shade = Image.new("RGBA", (n, n), (8, 28, 96, 0))
        shade.putalpha(Image.fromarray((np.roll(np.asarray(soft), int(n * 0.022), 0) * 0.42 * (tile & ~notch)).astype("uint8")))
        img = Image.alpha_composite(img, shade)
        inner = np.asarray(mask.filter(ImageFilter.MinFilter(2 * round(n * 0.0045) + 1))) > 0
        line = (notch & ~inner) * np.clip((yy - 0.24) / 0.16, 0, 1) * 0.85
        light = Image.new("RGBA", (n, n), (214, 230, 255, 0))
        light.putalpha(Image.fromarray((line * 255).astype("uint8")))
        img = Image.alpha_composite(img, light)
        # A thin line of light around the screen.
        core = np.asarray(Image.fromarray((tile * 255).astype("uint8")).filter(ImageFilter.MinFilter(2 * max(1, round(n * 0.003)) + 1))) > 0
        rim = Image.new("RGBA", (n, n), (255, 255, 255, 0))
        rim.putalpha(Image.fromarray(((tile & ~core & ~notch) * 70).astype("uint8")))
        img = Image.alpha_composite(img, rim)
    return img.convert("RGBa").resize((size, size), Image.BOX).convert("RGBA")


def entry(img):
    """PNG at 256, a 32-bit bitmap below: every version of Windows reads those."""
    if img.width >= 256:
        b = io.BytesIO()
        img.save(b, "PNG", optimize=True)
        return b.getvalue()
    n = img.width
    px = np.asarray(img)[::-1, :, [2, 1, 0, 3]]
    row = ((n + 31) // 32) * 4
    return struct.pack("<IiiHHIIiiII", 40, n, n * 2, 1, 32, 0, n * n * 4, 0, 0, 0, 0) + px.tobytes() + bytes(row * n)


if __name__ == "__main__":
    pics = [draw(s) for s in SIZES]
    data = [entry(p) for p in pics]
    at = 6 + 16 * len(data)
    head = struct.pack("<HHH", 0, 1, len(data))
    for p, d in zip(pics, data):
        head += struct.pack("<BBBBHHII", p.width % 256, p.width % 256, 0, 0, 1, 32, len(d), at)
        at += len(d)
    (OUT / "AppIcon.ico").write_bytes(head + b"".join(data))
    pics[-1].save(OUT / "AppIcon.png", optimize=True)
    if len(sys.argv) > 1:
        sheet = Image.new("RGB", (760, 560), (32, 32, 34))
        sheet.paste((243, 243, 243), (0, 280, 760, 560))
        for y in (12, 292):
            x = 12
            for p in reversed(pics):
                sheet.paste(p, (x, y), p)
                x += p.width + 12
        sheet.save(sys.argv[1])
