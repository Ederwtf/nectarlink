# Materials and glass

## The two layers

| Layer | What is in it | Drawn as |
|---|---|---|
| **Functional** | Tab bar, sidebar, toolbar, sheet, popover, menu, toast, floating button | Glass |
| **Content** | Lists, cards, text, media, forms, empty states | Opaque, semantic colors |

- *Apple:* no glass in the content layer. A switch or slider may take it on while a finger is moving it, not at rest.
- *Apple:* use it sparingly on custom controls.
- *Advice:* never glass on glass. A control on a glass bar is a plain fill or nothing.
- *Advice:* one glass shape per corner of the screen. If two float side by side, join them.

## Variants

| | Regular | Clear |
|---|---|---|
| For | Almost everything | Controls over photos and video |
| Blur (advice) | 20–40 px | 8–12 px |
| Fill (advice) | 60–80% of the surface color | 0–20%, with 35% black under it over bright media |
| Text on it | Yes | A symbol, or one word |

The larger the pane, the more opaque it is: a tab bar can be at 65%, a sheet is at 85% or more.

## Anatomy

From back to front: content → blur → fill → a one-pixel light edge, brighter on top → the control.

- One edge. Not an outer keyline, an inner rim *and* a gradient.
- A shadow only under what floats free, soft and wide, never on a bar that is fixed to an edge.
- No sheen painted on as a white gradient: it reads as plastic, and lowers contrast where the text is.

## Tint

- Glass has no color of its own. Text and symbols on it are neutral.
- Color the *background* of one primary action, at most two on the screen. Not its label.
- The selected tab may use the accent, on its symbol and label or on its capsule.

## Where content meets the bar

No divider. Content passes under and fades out, over a height of about the bar's own (*scroll edge effect*). Give the fade the page's color, from 0 to about 85%.

## Fallbacks: required, not optional

| When | Do |
|---|---|
| Reduce Transparency, or no blur on this system | Opaque fill (the elevated surface), keep the edge |
| Increase Contrast, high contrast | Opaque fill, a solid 1 px border in the text color or near it |
| Reduce Motion | No lens, no morph: a fade |
| Battery saver, no graphics card | As without blur |

Check legibility over white, black and a busy photo. If the text fails 4.5:1 on any of them, raise the fill; don't add a text shadow.

## In code

- **CSS:** `backdrop-filter: blur(24px) saturate(1.6)` with the `-webkit-` twin, inside `@supports`, over an opaque fill.
- **SwiftUI:** the system's own effect on the bar or button; leave lists alone. Standard bars have it already.
- **Compose:** draw the content into a `GraphicsLayer`, then draw that layer blurred under the bar (Android 12 and later); a solid fill before that.
- **QML:** the window's backdrop (Mica, Acrylic, a blurred compositor) under the sidebar and title bar, and an opaque page. Don't blur live content on every frame.
