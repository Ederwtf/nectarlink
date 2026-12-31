---
name: apple-design-skill
description: Designs, builds and audits interfaces that follow Apple's Human Interface Guidelines and the Liquid Glass layer model, on any stack (CSS, React, SwiftUI, Jetpack Compose, Qt Quick/QML). Use it to redesign a screen or a whole app, to write the code of the change, to choose a material, type, color, spacing or spring value, or to run the final audit. Also in Spanish, as in "rediseña esta pantalla al estilo Apple", "aplica Liquid Glass", "audita la interfaz" or "revisa el contraste y los tamaños táctiles".
---

# Apple design, applied

This skill joins two others and turns them into one way of working:

- [`apple-design`](../apple-design/SKILL.md) (Peilin Wu): review method, lenses, tokens with their sources, translation to other frameworks.
- [`emil-apple-design`](../emil-apple-design/SKILL.md) (Emil Kowalski): fluid motion, gestures, springs, materials on the web.

Read those when you need more depth. What is here is enough to redesign and to audit.

## The one rule

**Glass is for what floats, never for what is read.** Two layers: *content* (lists, cards, text, media) is
opaque and calm; the *functional* layer above it (tab bar, sidebar, toolbar, sheet, menu, toast) is the
only one made of glass. Most bad imitations of this style break this rule and nothing else.

## Modes

| Asked to | Mode | Do |
|---|---|---|
| Review, critique | **Audit** | Run [checklist.md](references/checklist.md). Report by severity, with file and line. Change nothing. |
| Redesign, improve | **Redesign** | Audit, then the loop below, section by section. |
| Write a new screen | **Build** | Pick the structure in [components.md](references/components.md), take values from `tokens/`, then audit. |
| "How would Apple do X?" | **Answer** | Open the one reference that covers it. Say what is Apple's rule and what is this skill's advice. |

## The redesign loop

Work in this order, because each step stands on the one before:

0. **References.** Open pictures of the *current* systems before you trust this skill or your memory, and measure them. → [visual-references.md](references/visual-references.md)
1. **Look at the app.** Take a screenshot of every main screen, light and dark, before touching code. Find where the colors, shapes and motion come from: change the source (tokens, theme), not each screen.
2. **Navigation.** Bars, sidebar, tabs. Put them in the functional layer and let content pass under. → sections 2, 3, 7
3. **Lists and content.** Opaque cells on a grouped background, one level of nesting, one type scale. → sections 4, 5, 7
4. **Modals.** Sheets, dialogs, menus, toasts. → section 7
5. **Motion.** Springs, press feedback, interruption, the way back. → section 8
6. **Audit.** Screenshots again, same screens, next to the references, then section 11. Report what fails, too.

After each step the app builds and its tests pass.

## The eleven sections

| | File | Open it for |
|---|---|---|
| 1 | [philosophy.md](references/philosophy.md) | The eight principles, content first, restraint. They win over everything below |
| 2 | [layers-liquid-glass.md](references/layers-liquid-glass.md) | Which layer is glass, its variants, what makes it glass, fallbacks |
| 3 | [layout-grid.md](references/layout-grid.md) | 8 pt grid, margins, safe areas, hierarchy, concentric corners |
| 4 | [typography.md](references/typography.md) | Scale, tracking, Dynamic Type, fonts you may use |
| 5 | [colors-semantic.md](references/colors-semantic.md) | Roles, light and dark, accent |
| 6 | [materials-depth.md](references/materials-depth.md) | Standard materials, vibrancy, what is above what |
| 7 | [components.md](references/components.md) | Tab bar, sidebar, toolbar, lists, buttons, sheets, menus |
| 8 | [motion.md](references/motion.md) | Springs, gestures, morphing, reduced motion |
| 9 | [platform-macos-ios.md](references/platform-macos-ios.md) | iPhone and Mac, sizes, and Android, Windows, Linux |
| 10 | [accessibility.md](references/accessibility.md) | Targets, contrast, transparency, text size, screen readers |
| 11 | [checklist.md](references/checklist.md) | The audit |

[visual-references.md](references/visual-references.md) has what iOS 27 and macOS 27 really look like, with measurements. [tokens/](tokens/) has the values as CSS, Tailwind and Swift.

## Licenses, trademarks and logos

These are requirements, not taste:

- **Fonts.** San Francisco and New York are licensed for software that runs on Apple's platforms. Never bundle them elsewhere or load them from a copy. Name the system font, and off Apple's platforms use the app's own font or an open one (Inter, Figtree).
- **Icons.** SF Symbols too: not in an Android, Windows, Linux or web app, not redrawn, never in a logo. Use the set the project has (Material Symbols, Phosphor, Lucide), with its license.
- **Apple's marks.** No Apple logo, no product name as a feature's name ("Dynamic Island", "Liquid Glass", "AirDrop") in what users read. Name what the thing does.
- **The project's own marks.** Don't redraw, recolor or put glass on the logo. Read the project's trademark file: a changed build of an open-source app often can't be published under its name.
- **Other people's logos** (players, services): unchanged, only to name what they stand for.
- **Text.** Paraphrase Apple's guidelines. Don't paste them into a repository.

## Working rules

- The user's platform comes first: keep Back on Android, the caption buttons on Windows, and the keyboard everywhere.
- Never lose a function to make a screen look calmer. Move it, and say where it went.
- Give the source of a number: *Apple* (stated in its guidelines) or *advice* (this skill's).
- When a check fails, say it failed.
