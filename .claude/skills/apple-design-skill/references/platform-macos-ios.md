# 9. Platforms

## Mac against iPhone

| | macOS | iOS |
|---|---|---|
| Body text | 13 pt | 17 pt |
| Target | 28, at least 20 | 44, at least 28 |
| Navigation | Sidebar, toolbar, menu bar | Tab bar, stack with Back |
| Density | High: several panes at once | One task on the screen |
| Hover | Yes: reveals, never the only way | None |
| Keyboard | All of it, with shortcuts in the menus | Text, and an external one |
| Secondary actions | Right click, toolbar | Swipe, long press, menu |
| Modal | Attached sheet, popover, another window | Sheet with heights |
| Dark background | Dark gray, tinted by the wallpaper | Black |
| Closing | Close button, ⌘W, Esc | Drag down, Cancel |

**iOS:** the tab bar in the thumb's reach, swipe from the edge to go back, controls that matter in the lower half.
**macOS:** a window that can be any size, hover states, every command in the menu bar with its shortcut, a sidebar that collapses.

## By size, not by device

| Width | Layout |
|---|---|
| Compact, under 600 | Tab bar, one column, sheets |
| Medium, 600–840 | Tab bar or a narrow sidebar, list and detail one at a time |
| Expanded, over 840 | Sidebar, list and detail side by side, popovers in place of sheets |

A phone on its side, a split screen and a small desktop window are all just a width and a height. A short window (under 480) takes the large titles away.

Don't stretch the phone's design over a window, or shrink the window's into a phone.

## Android

Take the hierarchy, the spacing, the type scale and the calm. Leave the habits to Android:

- Back (button and gesture, with its preview) closes sheets, dialogs and selections.
- Targets are 48 dp. Text is in `sp`.
- Wallpaper colors, if the app has them, go to the accent.
- Edge to edge, with the system bars' insets.
- Blur needs Android 12, a real lens Android 13. Both must have an opaque fallback, and battery saver turns them off.
- Predictable parts stay Material: snackbars, time pickers, the share sheet, permission dialogs.

## Windows and Linux

- Keep the system's caption buttons in their place, snap layouts, and the system menu.
- Mica or Acrylic is the window's glass: under the sidebar and the toolbar, not under the text.
- High contrast themes replace every color of yours. No transparency then.
- Linux may have no blur, no rounded corners and no title bar: everything must hold opaque.
- Ctrl, not ⌘. Settings, not Preferences. OK/Cancel order as the system has it.

## Layout that mirrors

In Arabic, Persian and Hebrew the sidebar, chevrons, swipes and Back flip. Clocks, media controls, phone numbers and logos don't.
