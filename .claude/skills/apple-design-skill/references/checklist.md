# 11. The audit

Run it on the built app, on real screens, light and dark. For each line: **pass**, **fail** (with file and line) or **not checked** (with why). Never leave a line out.

Severity: **blocker** (someone can't use it), **major** (breaks a rule of this skill), **minor** (craft).

## 0. The ten questions

Answer these first. A "no" to one of them is worth more than ten passes below.

- [ ] Content runs edge to edge, and scrolls under the bars
- [ ] Glass is on controls only
- [ ] The 8 pt grid holds
- [ ] One type scale, and it follows the text size
- [ ] Light and dark follow the system
- [ ] Nothing is under a camera, a system bar or the caption buttons
- [ ] Contrast 4.5:1, targets 44 pt
- [ ] What moves, moves on springs
- [ ] No glass on glass
- [ ] It feels native, not generic: put it beside a real app of that system and look

## 1. Layers
- [ ] Glass is only on bars, sidebars, sheets, menus, toasts and floating controls
- [ ] Cells, cards, tiles and fields are opaque or a standard material
- [ ] No painted sheen, one edge per pane
- [ ] Clear glass only over media
- [ ] Phone: content fades under the bar. Desktop: one even band
- [ ] Levels are in one order, each with its own way to show

## 2. Navigation
- [ ] 3–5 places on a phone, in one capsule; the same ones on wider screens, in the same order
- [ ] The sidebar reaches the window's edges, with accent symbols and a neutral selection
- [ ] The selected place shows without color too
- [ ] Bars don't cover the last row or the keyboard's field
- [ ] Back, Esc and gestures work everywhere

## 3. Lists and content
- [ ] One level of nesting at most
- [ ] Corners are concentric
- [ ] Rows ≥ 44 pt (48 dp), and the whole row acts
- [ ] Spacing from the 4/8 steps only
- [ ] Empty, loading, error and offline are drawn

## 4. Modals
- [ ] A sheet has one task and a visible way out
- [ ] It is inset, and its corners are concentric with the screen
- [ ] The scrim leaves the page recognizable
- [ ] Buttons are verbs; the destructive one is red and not the default

## 5. Type and color
- [ ] Sizes from the scale, nothing under 11 pt (10 on a desktop)
- [ ] 4.5:1 for text, 3:1 for symbols, measured, in both modes and on glass over white, black and a photo
- [ ] Neutral backgrounds, one accent, at most two tinted actions
- [ ] No hex values in screens

## 6. Motion
- [ ] Feedback on press, within 100 ms
- [ ] Springs from the tokens; no bounce without momentum
- [ ] Interruptible; leaves the way it came
- [ ] Menus grow out of their button; sheets rise with a spring and follow the finger
- [ ] Reduced motion replaces travel with fades

## 7. Accessibility
- [ ] Reduce Transparency, high contrast and no-blur systems get opaque surfaces
- [ ] 200% text: nothing cut or overlapping
- [ ] Every symbol button has a name; reading order is right
- [ ] Works by keyboard, with a visible ring
- [ ] Mirrors in right-to-left languages

## 8. Licenses and marks
- [ ] No Apple font, symbol, logo or sound in the app or the repository
- [ ] No Apple product name as a feature's name in what users read
- [ ] The project's logo is unchanged, and its trademark rules are met
- [ ] Every font, icon and copied file has its license beside it

## The report

```
Section        Pass  Fail  Not checked
0. Ten questions  9     1            0
1. Layers         6     0            0
…
Fails, by severity: what, where (file:line), what to do
Not checked: what, and what it would take
```
