# 5. Color and appearance

Name colors by their job. A screen never has a hex value in it.

## Roles

| Role | Light | Dark | For |
|---|---|---|---|
| `background` (grouped) | `#F2F2F7` | `#000000` | The page under cells |
| `surface` | `#FFFFFF` | `#1C1C1E` | Cell, card |
| `surface-elevated` | `#FFFFFF` | `#2C2C2E` | Sheet, menu, popover |
| `fill` | `#E5E5EA` | `#2C2C2E` | Field, segmented track, neutral button |
| `fill-strong` | `#D1D1D6` | `#3A3A3C` | Switch that is off, pressed fill |
| `label` | `#000000` | `#FFFFFF` | Titles, body |
| `label-secondary` | `rgb(60 60 67 / .73)` | `rgb(235 235 245 / .6)` | Subtitles |
| `label-tertiary` | `rgb(60 60 67 / .3)` | `rgb(235 235 245 / .3)` | Decoration, never text that matters |
| `separator` | `rgb(60 60 67 / .29)` | `rgb(84 84 88 / .6)` | Hairlines in a list |
| `accent` | the app's | the app's, lighter | The action, the selection |
| `destructive` | `#D70015` | `#FF6961` | Delete, unpair, end |

The grays are Apple's published ones; how they map to roles off Apple's platforms, and the high-contrast red, are this skill's advice. In SwiftUI and UIKit use the system's dynamic colors instead of any value here.

## Accent

- One accent. It means "you can act here" or "this one is selected". Nothing else is that color.
- Decoration, icon wells and headers are neutral. If icons need color, give the *well* the color and make the symbol white.
- It must reach 4.5:1 as text and 3:1 as a symbol, on the page *and* on a cell. A yellow or a honey needs a darker one for light mode.
- An accent that comes from the wallpaper changes the accent only. Backgrounds stay neutral.

## Light and dark

- The system decides, and the app follows at once, while it's open too. *Advice:* no switch of its own. If the app already has one, "Automatic" is its default and first choice; don't
  take it away from people who use it.
- Draw both from the start. Neither is the other one's leftover.

## Dark mode

- Not the light one inverted. What is higher is lighter; shadows do nothing there.
- Desktop windows are dark gray (about `#1E1E1E`) and not black, so the window has an edge.
- Tint large areas less, and check that an accent doesn't glow.

## Meaning

Color never says something alone. Add a symbol, a word or a shape: about 1 man in 12 can't tell red from green.
