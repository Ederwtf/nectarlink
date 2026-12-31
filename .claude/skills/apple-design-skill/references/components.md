# Components

## Tab bar (phone)

- 3 to 5 places, never actions. Symbol over label, both always there.
- Floating glass capsule. The selected one: accent on symbol and label, or on a capsule behind them.
- It may shrink while scrolling down, and comes back on scrolling up.
- Tapping the selected tab goes to its top.

## Sidebar (tablet, desktop)

- From about 600–700 px of width, in place of the tab bar, with the same places in the same order.
- Glass, full height, no divider: the edge of the content separates them.
- Selection: a filled rounded row. One selection only.

## Toolbar and title

- Title at the leading edge. Large title at the top of a list, small once it scrolls.
- At most three actions. The rest go into a menu. Group those that belong together on one pane of glass.
- Symbols without a container each; the bar is the container.

## Lists

- Grouped cells: one opaque surface for the group, 16–22 corners, hairline between rows that starts at the text and not at the icon. No line after the last.
- A row, from its leading edge: symbol, title with subtitle, value, accessory. At least 44 high.
- A chevron means "another screen". A switch acts right away. A checkmark marks one of a group. Never two of them in one row.
- The whole row is the target.
- The header is a quiet, small semibold line; the footer explains in one sentence.
- Empty: a symbol, what would be here, and the button that fills it.

## Buttons

| | Look | How many |
|---|---|---|
| Primary | Accent fill | 1 on the screen |
| Secondary | Neutral fill | A few |
| Plain | Accent text | In rows and bars |
| Destructive | Red text; red fill only in the dialog that confirms | — |

The label is a verb with its object: "Send file". Not "OK".

## Sheets

- For one task that starts and ends. Not a place, and no sheet on a sheet.
- Comes from below on a phone, with a grabber, and closes by dragging down. On a computer it is centered or hangs from the toolbar, and closes with Esc.
- Top corners 28–34. Above 85% opaque. The scrim is light: 20–32% in light mode, 40–50% in dark. The page behind is still recognizable.
- "Cancel" and the action always visible, also with the keyboard open.
- If something would be lost, ask before closing.

## Dialogs

- Only to confirm what can't be undone, or what the person must know now. Offer *undo* instead whenever you can.
- The title is the question. The buttons answer it: "Delete" and "Cancel", never "Yes" and "No".
- The destructive one is red and isn't the default. Cancel is where Esc or Back goes.

## Menus

- Grow from the button that opened them. Elevated and nearly opaque. Destructive ones last, after a line, in red.

## Switches and segmented controls

- Switch: accent track when on, `fill-strong` when off, white knob, no border. Distinct without its color, by where the knob is.
- Segmented: 2 to 5 short choices about the *same* content. Neutral track, a raised pane behind the chosen one.

## Toasts

- For what already happened. One line, one action at most. 4–6 seconds, longer with an action. Never for an error that needs an answer.
