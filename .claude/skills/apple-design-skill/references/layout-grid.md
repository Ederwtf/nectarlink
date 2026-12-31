# Layout

## Grid

8 pt grid, 4 pt for what is inside a control. Steps: **4 · 8 · 12 · 16 · 20 · 24 · 32 · 48**.

| Where | Value (advice) |
|---|---|
| Screen margin, phone | 16 (20 on a large one) |
| Screen margin, desktop | 20–24 |
| Between cards | 12–16 |
| Between sections | 24–32 |
| Inside a card or cell | 16 at the sides, 11–14 above and below |
| Icon to text | 12 |
| Title to subtitle | 2 |

Space inside a group is always less than space around it. If that holds, most borders can go.

## Hierarchy

- One primary thing per screen. It is the largest, or it has the accent, not both plus a badge.
- Group by nearness first, by a shared surface second, by a line last.
- **One level of nesting.** A tile inside a card inside a panel is two levels too many: take the panel away.
- Controls at the edges, content in the middle and under them.

## Safe areas

- Backgrounds run to every edge. Text and controls stay in the safe area.
- A floating bar sits 8–12 above the bottom inset. The list gets that much more padding at its end, so its last row can be scrolled clear of the bar.
- The keyboard moves what is being typed into, and nothing else.

## Corners

Concentric: `inner radius = outer radius − padding`. A 24 card with 12 of padding holds 12-radius tiles. If the result is under 6, use 6. A capsule's radius is half its height, and it stays so when the text grows.

| Thing | Radius (advice) |
|---|---|
| Small control, field | 10–12 |
| Cell group, card | 16–22 |
| Sheet, dialog | 28–34 |
| Tab bar, button | Capsule |

## Widths

Text lines stay under about 70 characters. On a wide window, settings and lists stop at 640–760 and stay centered or leading; they don't stretch.
