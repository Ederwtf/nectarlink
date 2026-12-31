# 2. The layer model

## Two layers

| Layer | What is in it | Drawn as |
|---|---|---|
| **Functional**, above | Tab bar, toolbar, sidebar, sheet, popover, menu, toast, the buttons that matter most | Glass |
| **Content**, below | Lists, cards, text, media, forms, empty states | Edge to edge, scrolls freely, opaque or a [standard material](materials-depth.md) |

- *Apple:* **no glass in the content layer.** A switch or slider may take it on while a finger moves it, not at rest.
- *Apple:* use it sparingly on custom controls.
- Content is seen, and scrolls, *under* the glass. A bar that takes its height away from the page isn't in this layer.
- *Advice:* never glass on glass. A control on a glass bar is a plain fill or nothing.
- *Advice:* buttons that belong together share one pane, with a thin line between them.

## Variants

| | Regular | Clear |
|---|---|---|
| For | Almost everything; anything with text | Controls over photos and video, and only there |
| Blur (advice) | 20–40 px | 8–12 px |
| Fill (advice) | 60–80% of the surface color | 0–20%, with 35% black under it over bright media |
| Text on it | Yes | A symbol, or one word |

The larger the pane, the more opaque it is: a tab bar can be at 65%, a sheet at 85% or more. Since iOS 27 the person chooses how tinted glass is, on a scale from clear to
tinted: treat your fill as a default, not as a constant.

## What makes it glass

From back to front: content → blur → fill → edge → the control.

- **Refracts.** Within 8–30 px of the edge the picture behind bends inward; the middle is calm. With no lens on this system, leave it out. A gradient in its place looks fake.
- **Reflects.** One line of light along the edge, brightest where the light comes from and opposite to it. Under it the edge is a little darker.
- **Adapts.** Over something light the glass gets lighter and what is on it darker, together.
- A shadow only under what floats free, soft and wide. Never on a bar that is fixed to an edge.
- No white gradient painted on as a sheen.

## Tint

- Glass has no color of its own. Text and symbols on it are neutral.
- Color the *background* of one primary action, at most two on the screen. Not its label.
- The selected tab takes the accent, on its symbol and label or on its capsule.

## Where content meets a bar

- **Floating bar** (phone): no divider. Content fades out under it, over about the bar's own height.
- **Window toolbar** (desktop, since macOS 27): one even frosted band across the whole width, with a hairline under it once something has scrolled there. Not a gradient.

## Fallbacks: required, not optional

| When | Do |
|---|---|
| Reduce Transparency, or no blur on this system | Opaque fill (the elevated surface), keep the edge |
| Increase Contrast, high contrast | Opaque fill, a solid 1 px border in the text color or near it |
| Reduce Motion | No lens, no morph: a fade |
| Battery saver, a weak or no graphics chip | As without blur, or a smaller copy with fewer samples |

Check legibility over white, black and a busy photo. If text fails 4.5:1 on any of them, raise the fill; don't add a text shadow.

## In code

- **CSS:** `backdrop-filter: blur(24px) saturate(1.6)` with the `-webkit-` twin, inside `@supports`, over an opaque fill.
- **SwiftUI:** the system's own effect on the bar or button; leave lists alone. Standard bars have it already.
- **Compose:** draw the content into a `GraphicsLayer`, then draw that layer blurred under the bar (Android 12 and later); a solid fill before that.
- **QML:** a `ShaderEffectSource` of the page (`live` only while it moves or is open) through `MultiEffect` under the bar; an opaque band on a software renderer.
- **Win32:** capture the display without your own window (`WDA_EXCLUDEFROMCAPTURE`), or the glass shows itself. Draw only when what is behind changed.
