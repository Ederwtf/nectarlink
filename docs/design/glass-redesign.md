# The Glass Redesign

What was wrong with Glass, the rules it follows now, what changed in each section, and the audit. It
was redrawn twice, both before 0.1.8. The first time made it solid, neutral and legible. It still
looked like the old app in quieter colours, so the second time began with pictures of the current
desktop and phone systems, measured, and changed the layout, the type and the parts themselves.

The rules are the project skill's, `.claude/skills/apple-design-skill`, which comes from Apple's Human
Interface Guidelines. Its `references/visual-references.md` lists the pictures and what was measured
on them. Nothing of Apple's is in the apps: no font, symbol, sound, logo or product name. The type is
Figtree, the icons Material Symbols, and NectarLink's logo is as it was.

The apps are Qt Quick on the PC and Compose on the phone, so the changes are there and in
`tokens.json`, not in CSS, SwiftUI or React. The other themes look as they did.

## What was found

| Where | Problem |
|---|---|
| Every page | Cards, tiles and fields were see-through too. Glass on glass: text lost contrast over a bright wallpaper, and nothing said what floats |
| Every page | Sheen, bevels and rims painted on by a shader and gradients, a second edge on many panes |
| Every page | Surfaces took on the accent, so a green or a peach seed tinted the whole app |
| Every page | Still Material or Fluent once those were gone: outlined fields, buttons and chips, a page title in a bar of its own, peach cards |
| Dialogs | 95% opaque without a blur: the page's text showed through as ghosts. On the phone some had another surface |
| Phone's dock | Blurred by 2 dp only, so what scrolled under it ran into the labels |
| Phone's tools | Five headers of their own, each a little different |
| PC's side bar | A column of small icons without names, and the page beginning under a line |

## The rules

1. **Two layers.** What you read is opaque. Glass is for what floats over it: the PC's title bar and side
   bar, and on the phone the tab bar and the round buttons at the top.
2. **The page goes from edge to edge** and scrolls under the bars. On the phone it fades as it gets there;
   on the PC it passes under one even band.
3. **Sheets, menus and dialogs are opaque**, because neither app can blur what's under them. A phone's sheet
   is 8 dp inside the screen's edges, with corners that run alongside the screen's.
4. **One accent**, from the seed or the wallpaper, on neutral surfaces. Page, card, tile: each a step, seen by
   its fill and not by a line. A card that asks for something is a card like the others; its button has the accent.
5. **Hierarchy by size and weight:** one scale, from 34 for a page's name to 11 for a tab's.
6. **Light or dark as the system is.** Glass has no setting of its own for that; the other themes keep theirs.
7. **One edge to a pane**, of one strength all round. No painted light.
8. **Always a solid version**: Windows' high contrast; on the phone battery saver, raised contrast,
   high contrast text, blurs turned off, and Android 12 and older. Fields have their outline back there.
9. **Every pair of colours is checked**: `cargo xtask tokens` fails when text on Glass is under 4.5:1
   with any accent.

## Section by section

| Section | PC | Phone |
|---|---|---|
| Navigation | The side bar has the pages' names beside coloured icons once the window has room, and a neutral pill for the one you're on. The title bar is one blurred band, its buttons in capsules | A tab bar 62 dp high, 21 from the edges: an icon over a word, the picked one in the accent on its own pill. At the top, round glass buttons only; the page's name is large in the page and small in the bar once that has scrolled away |
| Home | Quiet groups with hairlines | The device as a large badge, its name and one line under it. Actions as tiles with a disc, the first one's filled |
| Settings | Groups with small coloured icons | The same, with the value beside the name and a chevron |
| Tools | | Chat, Control PC, Deck, the recorder, the webcam, the history and the guide have one bar (`kit/ToolTitle.kt`): Back on glass, the name in the middle, the buttons in a capsule |
| Chat | Your own bubbles are the accent, the others' neutral | The same. The field and its buttons float over the page, without a band |
| Parts | A switch, a segmented control and a slider of one family | The same: `kit/Switch.kt`, `Segments.kt`, `Slider.kt`, `Chip.kt`, `Field.kt` |
| Modals | Opaque sheets, menus and notices with one lit edge, over a 28% (light) or 50% (dark) dim | One sheet (`kit/Sheet.kt`), and one question (`kit/Dialogs.kt`): narrow, with two capsules as wide as each other, or under each other where the words don't fit. Red for what deletes |
| Motion | Kept: springs, `Glide` and `Sheet` already come and go the same way (`docs/technical/motion.md`) | Buttons, chips and tiles answer a press with the tokens' spring. The switch's knob stretches |

## Colours, material and type

In `tokens.json` under `themes.glass`: `variants` holds the neutral roles for light, dark and black,
`material` the bars' strength, edge, line, blur and dim, `shape` the corners and `phoneType` the phone's
scale. The accent roles come from Bloom's seeds, which have a **Blue** since the second time.

## The audit

Run on 2026-12-31 with the skill's checklist: the PC app built with Qt 6.12.1 and run on Linux, its QML
pages and the phone's Home, Settings, tools, questions and sheets drawn off screen in light, dark and
black, at 200% text and from right to left. Nothing was run on a real phone, on Windows or on a Mac.

### The ten questions

| | PC | Phone |
|---|---|---|
| Content runs edge to edge, and scrolls under the bars | Yes | Home and Settings: yes. The tools' pages still start under their bar |
| Glass is on controls only | Yes | Yes |
| The 8 pt grid holds | Mostly | Mostly: some gaps are 6, 10 or 14 dp |
| One type scale, and it follows the text size | Yes, with **App size** | Yes, with the phone's text size |
| Light and dark follow the system | Yes | Yes |
| Nothing is under a camera, a system bar or the caption buttons | Yes, not seen on Windows | Yes, not seen on a phone |
| Contrast 4.5:1, targets 44 pt | Contrast yes. Buttons and rows are 30 to 36 px high, for a pointer | Contrast yes. The chips look 32 dp high and answer over 48 |
| What moves, moves on springs | Yes | Yes |
| No glass on glass | Yes | Yes |
| It feels native, not generic | Beside the pictures, yes. The caption buttons are the system's, on the right | Beside the pictures, yes. The type and the icons are the app's own |

### The sections

| Section | Pass | Fail | Not checked |
|---|---|---|---|
| 1. Layers | 6 | 0 | 0 |
| 2. Navigation | 3 | 1 | 1 |
| 3. Lists and content | 3 | 1 | 1 |
| 4. Modals | 4 | 0 | 0 |
| 5. Type and color | 3 | 1 | 0 |
| 6. Motion | 3 | 1 | 1 |
| 7. Accessibility | 3 | 0 | 2 |
| 8. Licenses and marks | 4 | 0 | 0 |

No blocker and nothing major. What fails is minor:

- **Navigation:** the phone has two places, not three to five. The app has no third one of that weight.
- **Lists:** the gaps off the 4 and 8 steps, about 90 on the phone, which the other themes share.
- **Type and color:** a few colours are written in the screens and not in the tokens: device drawings, the
  recording light, the desk clock, the sections' own colours in Settings.
- **Motion:** the desk clock, Fluent's side bar and a few overlays have durations of their own.

Not checked, and what it takes:

- **Navigation:** whether the keyboard covers a field on the phone. A phone.
- **Lists:** every empty, loading, error and offline state in the new colours. Those on Home, Settings,
  Notifications and the history were seen. The webcam's page wasn't drawn: it needs a real surface.
- **Motion:** a button that becomes the menu it opens. Menus grow out of their button, and the glass itself
  doesn't change shape.
- **Accessibility:** TalkBack and Narrator reading the changed screens, and Windows with **Transparency effects**
  off, where the system draws its backdrop solid. A phone and a Windows PC.
- **Smoothness of the blur while scrolling.** It covers the bars only, but a slow phone has to show it.

The tests hold the rules from here on: `tst_theme_backdrop.qml`, `tst_glassframe.qml`, `tst_toggle.qml` and
`tst_segmented.qml` on the PC, `GlassThemeTest` and `MainPicturesTest` on the phone. With `NECTARLINK_PICTURES`
set to a folder, the last one saves the phone's screens as pictures.

`docs/screenshots` still shows the look before this.
