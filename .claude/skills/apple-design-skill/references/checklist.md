# The audit

Run it on the built app, on real screens, light and dark. For each line: **pass**, **fail** (with file and line) or **not checked** (with why). Never leave a line out.

Severity: **blocker** (someone can't use it), **major** (breaks a rule of this skill), **minor** (craft).

## 1. Layers
- [ ] Glass is only on bars, sidebars, sheets, menus, toasts and floating controls
- [ ] Cells, cards, tiles and fields are opaque
- [ ] No glass on glass, no painted sheen, one edge per pane
- [ ] Content fades under bars; no hard divider

## 2. Navigation
- [ ] 3–5 places on a phone; the same ones on wider screens, in the same order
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
1. Layers         4     0            0
…
Fails, by severity: what, where (file:line), what to do
Not checked: what, and what it would take
```
