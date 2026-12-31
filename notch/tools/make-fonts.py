#!/usr/bin/env python3
"""Makes the fonts in src/Bisel/Assets/Fonts.

    python3 tools/make-fonts.py <folder with Inter's extras/ttf> <material-symbols-rounded.woff2>

Inter (SIL OFL 1.1) is cut down to Latin text. The icons are a subset of Material Symbols Rounded (Apache 2.0), once in outline and once filled, put at the code
points of Segoe Fluent Icons: the interface names an icon once, and Windows' own icon font stays the fallback. Needs fonttools and brotli.
"""
import sys
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont, newTable
from fontTools.varLib import instancer

OUT = Path(__file__).resolve().parent.parent / "src/Bisel/Assets/Fonts"

ICONS = {
    0xE700: "menu", 0xE701: "wifi", 0xE702: "bluetooth", 0xE706: "sunny", 0xE708: "bedtime", 0xE70B: "sticky_note_2", 0xE70D: "keyboard_arrow_down", 0xE70E: "keyboard_arrow_up",
    0xE70F: "edit", 0xE710: "add", 0xE711: "close", 0xE713: "settings", 0xE714: "videocam", 0xE715: "mail", 0xE718: "keep", 0xE71A: "stop", 0xE71B: "link", 0xE71D: "extension",
    0xE720: "mic", 0xE721: "search", 0xE724: "send", 0xE72A: "arrow_forward", 0xE72B: "arrow_back", 0xE72C: "refresh", 0xE72E: "lock", 0xE73E: "check", 0xE74D: "delete",
    0xE74F: "volume_off", 0xE753: "cloud", 0xE756: "terminal", 0xE765: "keyboard", 0xE767: "volume_up", 0xE768: "play_arrow", 0xE769: "pause", 0xE76B: "chevron_left",
    0xE76C: "chevron_right", 0xE774: "language", 0xE77A: "keep_off", 0xE77B: "person", 0xE787: "calendar_today", 0xE790: "palette", 0xE7BA: "warning", 0xE7C8: "smart_toy", 0xE7ED: "notifications_off",
    0xE7F4: "desktop_windows", 0xE7F6: "headphones", 0xE7FC: "sports_esports", 0xE80F: "home", 0xE823: "schedule", 0xE838: "folder_open", 0xE83E: "battery_charging_full",
    0xE83F: "battery_full", 0xE851: "battery_alert", 0xE877: "mobile_vibrate", 0xE892: "fast_rewind", 0xE893: "fast_forward", 0xE896: "download", 0xE898: "upload", 0xE8A5: "description",
    0xE8A7: "open_in_new", 0xE8B7: "folder", 0xE8BD: "chat_bubble", 0xE8C8: "content_copy", 0xE8D6: "music_note", 0xE8E5: "file_open", 0xE8EA: "mobile", 0xE90F: "build",
    0xE916: "timer", 0xE930: "check_circle", 0xE943: "code", 0xE945: "bolt", 0xE946: "info", 0xE950: "memory", 0xE99A: "auto_awesome", 0xE9D9: "monitoring", 0xE9E9: "tune",
    0xE921: "remove", 0xEA39: "error", 0xEA8F: "notifications", 0xEB9F: "image", 0xEC8F: "unfold_more", 0xEDE1: "ios_share", 0xEF3C: "colorize",
}
# Icons that mean the same in both, but only read well filled (as on every player).
SOLID = {"play_arrow", "pause", "fast_rewind", "fast_forward", "stop"}


def text(folder: Path):
    for weight in ("Regular", "Medium", "SemiBold", "Bold"):
        o = subset.Options()
        o.layout_features = ["kern", "liga", "calt", "ccmp", "locl", "mark", "mkmk", "tnum", "case", "ss03", "cv11"]
        o.name_IDs, o.notdef_outline, o.hinting = ["*"], True, False
        font = subset.load_font(str(folder / f"Inter-{weight}.ttf"), o)
        s = subset.Subsetter(o)
        s.populate(unicodes=[*range(0x20, 0x250), *range(0x2B0, 0x370), *range(0x1E00, 0x1F00), *range(0x2010, 0x2070), 0x20AC, 0x2116, 0x2122, *range(0x2190, 0x219A),
                             0x2212, 0x2248, 0x2260, 0x2264, 0x2265, 0x25CF, 0x2713])
        s.subset(font)
        # No fitting to the pixel grid: it makes some sizes taller than others. Smoothed both ways at every size instead.
        font["gasp"] = newTable("gasp")
        font["gasp"].version, font["gasp"].gaspRange = 1, {0xFFFF: 0x000A}
        font.save(OUT / f"Inter-{weight}.ttf")


def icons(source: Path):
    for family, fill in (("Bisel Symbols", 0), ("Bisel Symbols Fill", 1)):
        font = TTFont(source)
        order = set(font.getGlyphOrder())
        # The filled master of a glyph is one that the font swaps in at FILL = 1.
        font = instancer.instantiateVariableFont(font, {"FILL": fill, "GRAD": 0, "opsz": 20, "wght": 500})
        chosen = {}
        for code, name in ICONS.items():
            solid = f"{name}.fill"
            chosen[code] = solid if (fill or name in SOLID) and solid in order else name
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap = dict(chosen)
        o = subset.Options()
        o.layout_features, o.notdef_outline, o.hinting, o.name_IDs = [], True, False, ["*"]
        o.drop_tables += ["GSUB", "GPOS", "GDEF", "STAT", "MVAR", "HVAR"]
        s = subset.Subsetter(o)
        s.populate(unicodes=list(chosen))
        s.subset(font)
        # The drawings fill 20 of 24 units; Segoe's fill the whole em. A smaller em makes both the same size at the same font size.
        em = font["head"].unitsPerEm
        font["head"].unitsPerEm = round(em / 1.16)
        # Centered in the line: as much above the middle of the drawing's box as below it.
        glyf, middle = font["glyf"], None
        box = glyf[chosen[0xE710]]  # "add" is symmetric around the middle
        middle = (box.yMin + box.yMax) / 2
        half = round(em * 0.55)
        up, down = round(middle + half), round(middle - half)
        hhea, os2 = font["hhea"], font["OS/2"]
        hhea.ascent, hhea.descent, hhea.lineGap = up, down, 0
        os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap, os2.usWinAscent, os2.usWinDescent = up, down, 0, up, max(0, -down)
        os2.usWeightClass = 400
        os2.fsSelection = 0x40
        font["head"].macStyle = 0
        name = font["name"]
        name.names = [n for n in name.names if n.nameID in (0, 13, 14)]
        for i, v in ((1, family), (2, "Regular"), (3, family), (4, family), (5, "Version 1.000"), (6, family.replace(" ", "")),
                     (10, "A subset of Material Symbols Rounded at the code points of Segoe Fluent Icons. Changed from the original.")):
            name.setName(v, i, 3, 1, 0x409)
        font.flavor = None
        font.save(OUT / (family.replace(" ", "") + ".ttf"))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    text(Path(sys.argv[1]))
    icons(Path(sys.argv[2]))
    for f in sorted(OUT.glob("*.ttf")):
        print(f.name, f.stat().st_size)
