# 3. Grid and layout

## Grid

Base 8 pt, 4 pt for what is inside a control. Steps: **4 · 8 · 12 · 16 · 20 · 24 · 32 · 48**.

| Where | Value |
|---|---|
| Side margin, phone | 16–20 |
| Side margin, desktop | 20–24 |
| Between cards | 12–16 |
| Between sections | 24–32 |
| Inside a cell | 16 at the sides, 11–14 above and below on a phone; 12 and 8 on a desktop |
| Icon to text | 12 |
| Title to subtitle | 2 |

Space inside a group is always less than space around it. If that holds, most borders can go.

## Hierarchy

Importance shows in this order: **place → size → weight → opacity → space around it**. Color comes last.

- One primary thing per screen. It is the largest, or it has the accent, not both plus a badge.
- Group by nearness first, by a quiet shared surface second, by a line last.
- **One level of nesting.** A tile inside a card inside a panel is two too many: take the panel away.
- **Progressive disclosure.** Show what most people need now. The rest is one step away, behind a row that says what's there, not behind "Advanced".

## Safe areas

- Backgrounds and scrolling content run to every edge. Text and controls stay in the safe area: camera, home gesture, status and navigation bars, the Mac's menu bar, a window's
  caption buttons.
- A floating tab bar keeps the same margin at the sides and below it (21 on iOS 27), or sits on the bottom inset where that is larger. The list gets the bar's height more at its
  end, so its last row can be scrolled clear.
- The keyboard moves what is being typed into, and nothing else.

## Corners

Concentric: `inner radius = outer radius − padding`. A 24 card with 12 of padding holds 12-radius tiles. If the result is under 6, use 6. A capsule's radius is half its height, and
it stays so when the text grows.

| Thing | Radius (advice) |
|---|---|
| Field, small control | 8–12 on a desktop, capsule on a phone |
| Cell group | 10–12 on a desktop, 22–26 on a phone |
| Card, tile | 16–24 |
| Sheet | The screen's or window's radius minus its inset, at least 28 on a phone |
| Tab bar, button | Capsule |

## Widths

Text lines stay under about 70 characters. On a wide window, settings and lists stop at 640–760 and stay leading or centered; they don't stretch.
