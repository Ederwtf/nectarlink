# 10. Accessibility and quality

## Numbers

| | Required | Source |
|---|---|---|
| Text | 4.5:1; 3:1 from 18 pt, or 14 pt bold | Apple, WCAG AA |
| Symbols, control edges, focus ring | 3:1 | WCAG AA |
| Target on a phone | 44 × 44 pt (48 dp on Android), never under 28 | Apple, Material |
| Target on a computer | 28, never under 20 | Apple |
| Text growth | 200% with nothing cut | Apple, WCAG |
| Flashing | Under 3 a second | WCAG |

Text on glass is measured against the worst thing that can pass behind it, not against the mockup.

A small symbol can have a large target: pad the touch area, not the drawing.

## System settings to obey

| Setting | What the app does |
|---|---|
| Reduce Transparency | Glass turns opaque |
| Increase Contrast, high contrast | Borders, darker secondary text, no translucency |
| Reduce Motion | Fades in place of movement, no autoplay |
| Bold Text, text size | Follows both |
| Differentiate Without Color | Shapes and words beside every color |

On the web: `prefers-reduced-transparency`, `prefers-contrast`, `forced-colors`, `prefers-reduced-motion`. On Android: high contrast text, animator scale, font scale.

Every state needs its contrast: rest, hover, pressed, selected, focused, disabled where it says something, in light, dark and high contrast.

## Screen readers (VoiceOver, TalkBack, Narrator)

- Every control has a name, a role and a state. A symbol alone needs a label; a decorative one is hidden.
- A row is read as one thing, with its actions.
- A sheet takes the focus, keeps it, and gives it back to what opened it.
- What changes by itself (a finished transfer) is announced, once and politely.

## Keyboard

- Everything reachable with Tab and arrows, in reading order. The ring is always visible for the keyboard, and has 3:1.
- Esc closes the topmost thing only.
- No gesture is the only way to do something.
