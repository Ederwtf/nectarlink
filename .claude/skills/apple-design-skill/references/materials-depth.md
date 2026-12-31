# 6. Materials and depth

## Standard materials: for content

*Apple* names four, from the most to the least see-through: **ultra-thin, thin, regular, thick**. They separate areas inside the content layer: a sidebar's group, a caption
on a photo, a well.

| | Fill over the blur (advice) | For |
|---|---|---|
| Ultra-thin | 30–45% | A label on a photo |
| Thin | 50–60% | A tile over wallpaper |
| Regular | 70–80% | A section that must be told from the page |
| Thick | 85–92% | Anything with paragraphs |

- Choose by what the area *is*, not by the color you see: it changes with what is behind.
- The more contrast the text needs, the thicker the material.
- On a plain page none of them shows anything. Use an opaque surface and save the work.

## Vibrancy

Text on a material takes its color from what is behind: mix the label color in at 100 / 73 / 40% for primary, secondary and tertiary. Without vibrancy on your system, use
solid label colors. Never put tertiary text on thin materials.

## What is above what

One order for the whole app, and nothing outside it:

| Level | What | How it shows |
|---|---|---|
| 0 | Page | The background, flat |
| 1 | Cell group, card | Another surface color. No shadow, no border |
| 2 | Bars | Glass, content passing under |
| 3 | Menu, popover, toast | Glass or an elevated surface, a wide soft shadow |
| 4 | Sheet, dialog | More opaque, a scrim under it |

- Something at a level never casts its shadow on its own level.
- **Light mode** separates with shade and surface color. **Dark mode** separates with *lighter* surfaces and a faint edge; shadows do nothing there.
- Shadows: wide and weak (`0 8 28` at 12%, 40% in the dark). Never two under one thing.
- A highlight is one physical pixel, along the edge that faces the light.

## On the desktop

- The window has the system's blur: under the sidebar and the toolbar, not under the text.
- The window's content is opaque. A panel floating over the desktop without a window (Control Center) has no plate behind its tiles: each tile is its own glass.
- An inactive window loses color: accents turn gray, glass turns flat.
