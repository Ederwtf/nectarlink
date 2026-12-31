# The Glass Redesign

What was wrong with Glass, the rules it follows now, what changed in each section, and the audit.
Apple's Human Interface Guidelines were the reference for the rules, through the project skill
`.claude/skills/apple-design-skill`. Nothing of Apple's is in the apps: no font, symbol, sound,
logo or product name. The type is Figtree, the icons Material Symbols, and NectarLink's logo is as it was.

The apps are Qt Quick on the PC and Compose on the phone, so the changes are there and in
`tokens.json`, not in CSS, SwiftUI or React.

## What was found

| Where | Problem |
|---|---|
| Every page | Cards, tiles and fields were see-through too. Glass on glass: text lost contrast over a bright wallpaper, and nothing said what floats |
| Every page | Sheen, bevels and rims painted on by a shader and gradients, a second edge on many panes |
| Every page | Surfaces took on the accent, so a green or a peach seed tinted the whole app |
| Dialogs | 95% opaque without a blur: the page's text showed through as ghosts. On the phone some of them had another surface |
| Phone's dock | Blurred by 2 dp only, so what scrolled under it stayed legible and ran into the labels. No fade behind it, unlike the other looks |
| Questions that delete | The same colour as Cancel on the phone |
| Phone's buttons | Only the dock gave under a finger. One that couldn't be used was a heavier grey than one that could |

## The rules

1. **Two layers.** What you read is opaque. Glass is for what floats over it and is always there: the
   side and title bars, the dock.
2. **Sheets, menus and dialogs are opaque**, because neither app can blur what's under them.
3. **One accent**, from the seed or the wallpaper, on neutral surfaces. Page, card, tile: each a step.
4. **One edge to a pane**, of one strength all round. No painted light.
5. **Always a solid version**: Windows' high contrast; on the phone battery saver, raised contrast,
   high contrast text, blurs turned off, and Android 12 and older.
6. **Every pair of colours is checked**: `cargo xtask tokens` fails when text on Glass is under 4.5:1
   with any accent.

## Section by section

| Section | PC | Phone |
|---|---|---|
| Navigation | The side and title bars are one pane, 72% light and 70% dark over the window's backdrop. The page is opaque. The picked page is a tint, a filled icon and strong text | The dock blurs and bends the page under it, at the same strengths. The page fades behind it. The picked tab is a solid pill with a filled icon |
| Lists | Cards, rows, tiles and fields are opaque, seen by their fill and not by a line | The same. Hairlines only between rows |
| Modals | Opaque sheets, menus and notices with one lit edge, over a 28% (light) or 50% (dark) dim | One surface for every sheet and dialog, the same dim, red for what deletes |
| Motion | Kept: springs, `Glide` and `Sheet` already come and go the same way (`docs/technical/motion.md`). A device in the side bar answers a press as the rest does | Buttons answer the press with the tokens' spring. The dock's fade comes and goes with it |

## Colours and material

In `tokens.json` under `themes.glass`: `variants` holds the neutral roles for light, dark and black,
`material` the bars' strength, edge, line, blur and dim, `shape` the corners. The accent roles come
from Bloom's seeds.

## The audit

Run on 2026-12-31 with the skill's checklist: the PC app built with Qt 6.12.1 and run on Linux, its QML
pages and the phone's Home, Settings, dialogs and sheets drawn off screen in light, dark and black.
Nothing was run on a real phone, on Windows or on a Mac.

| Section | Pass | Fail | Not checked |
|---|---|---|---|
| 1. Layers | 4 | 0 | 0 |
| 2. Navigation | 2 | 1 | 1 |
| 3. Lists and content | 3 | 1 | 1 |
| 4. Modals | 3 | 0 | 0 |
| 5. Type and color | 3 | 1 | 0 |
| 6. Motion | 3 | 1 | 0 |
| 7. Accessibility | 3 | 0 | 2 |
| 8. Licenses and marks | 4 | 0 | 0 |

No blocker and nothing major. What fails is minor, was there before, and is left as it is:

- **Navigation:** the phone has two places, not three to five. The app has no third one of that weight.
- **Lists:** some gaps are 6, 10 or 14 dp, off the 4 and 8 steps (about 90 on the phone).
- **Type and color:** a few colours are written in the screens and not in the tokens: device drawings, the
  recording light, the desk clock.
- **Motion:** the desk clock, Fluent's side bar and a few overlays have durations of their own.

Not checked, and what it takes:

- **Navigation:** whether the keyboard covers a field on the phone. A phone.
- **Lists:** every empty, loading, error and offline state in the new colours. Those on Home, Settings and
  Notifications were seen.
- **Accessibility:** TalkBack and Narrator reading the changed screens, and Windows with **Transparency effects**
  off, where the system draws its backdrop solid. A phone and a Windows PC.
- **Smoothness of the dock's blur while scrolling.** It covers the dock only, but a slow phone has to show it.

The tests hold the rules from here on: `tst_theme_backdrop.qml`, `tst_toggle.qml` and `tst_segmented.qml` on the
PC, `GlassThemeTest` and `MainPicturesTest` on the phone. With `NECTARLINK_PICTURES` set to a folder, the last one
saves the phone's screens as pictures.

`docs/screenshots` still shows the look before this.
