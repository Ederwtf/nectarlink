# 7. Shapes and components

Capsules for large controls and bars, continuous corners for surfaces, concentric with what they are in ([layout-grid.md](layout-grid.md#corners)).

## Tab bar (phone)

- 3 to 5 places, never actions. Symbol over label, both always there. Search can be the last one.
- **One** glass capsule, 62 high, with the same margin at the sides and below. Not a bar with a separate button beside it.
- The selected one: a capsule inside it, symbol and label in the accent. The capsule slides to the next with a spring and stretches a little on the way.
- It may shrink while scrolling down, and comes back on scrolling up.
- Tapping the selected tab goes to its top.

## Sidebar (tablet, desktop)

- From about 600–700 px of width, in place of the tab bar, with the same places in the same order.
- It reaches the window's top, side and bottom edges. A hairline or its own tone separates it from the page, not a gap.
- Rows 32 high on a desktop, 44 or more by touch. Symbols in the accent, labels in the label color.
- Selection: a neutral gray fill, semibold label. The accent is for the symbol. One selection only.
- Section headers small, gray, semibold. Settings and the account at its end.

## Toolbar and title

- Desktop: an even frosted band about 52 high, the title at its leading edge, content under it. Phone: a large title that shrinks into the bar.
- At most three actions, 36 high (44 by touch). The rest go into a menu. Those that belong together share one glass capsule with thin lines between them.
- Symbols without a container each; the capsule is the container.

## Lists

- **Inset grouped**: one opaque surface for the group, hairline between rows that starts at the text and not at the icon. No line after the last.
- A row, from its leading edge: symbol, title with subtitle, value, accessory. At least 44 high.
- A chevron means "another screen". A switch acts right away. A checkmark marks one of a group. Never two of them in one row.
- The whole row is the target.
- The header is a quiet, small semibold line; the footer explains in one sentence.
- Empty: a symbol, what would be here, and the button that fills it.

## Buttons

| | Look | How many |
|---|---|---|
| In navigation: bars, over media | Glass, neutral symbol | At most 3 |
| Primary, in content | Accent fill (*filled*) | 1 on the screen |
| Secondary, in content | Gray or pale accent fill (*tinted*) | A few |
| Plain | Accent text | In rows and bars |
| Destructive | Red text; red fill only in the dialog that confirms | — |

The label is a verb with its object: "Send file". Not "OK".

## Sheets

- For one task that starts and ends. Not a place, and no sheet on a sheet.
- Comes from below on a phone, with a grabber, and closes by dragging down. On a computer it is centered or hangs from the toolbar, and closes with Esc.
- **Inset**: a margin of 6–12 on every side, so the page shows around it, and corners concentric with the screen's. At full height it reaches the edges.
- Half height first when that is enough, with the page still in reach.
- Round 44 pt buttons in its header: close at the leading edge, the action at the trailing one, the title between or beside them.
- Above 85% opaque. The scrim is light: 20–32% in light mode, 40–50% in dark. The page behind is still recognizable.
- "Cancel" and the action always visible, also with the keyboard open.
- If something would be lost, ask before closing.

## Dialogs

- Only to confirm what can't be undone, or what the person must know now. Offer *undo* instead whenever you can.
- The title is the question. The buttons answer it: "Delete" and "Cancel", never "Yes" and "No".
- The destructive one is red and isn't the default. Cancel is where Esc or Back goes.

## Menus

- Grow *out of* the button that opened them: the button's shape becomes the menu's, and goes back into it. Elevated and nearly opaque. Destructive ones last, after a line, in red.

## Switches and segmented controls

- Switch: accent track when on, `fill-strong` when off, white knob, no border. Distinct without its color, by where the knob is.
- Segmented: 2 to 5 short choices about the *same* content. Neutral track, a raised pane behind the chosen one.

## Toasts

- For what already happened. One line, one action at most. 4–6 seconds, longer with an action. Never for an error that needs an answer.

## Symbols

SF Symbols on Apple's platforms. Elsewhere the project's own set, with the same habits: one weight that matches the text beside it, outlined at rest, filled when selected, the optical
size set to the size.
