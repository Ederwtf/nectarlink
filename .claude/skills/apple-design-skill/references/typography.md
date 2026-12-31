# 4. Typography

## Scale (Apple, default size on iPhone; pt = CSS px = dp)

| Style | Size / line | Weight | Tracking (advice) |
|---|---|---|---|
| Large title | 34 / 41 | Bold | −0.02 em |
| Title 1 | 28 / 34 | Bold | −0.02 em |
| Title 2 | 22 / 28 | Bold | −0.015 em |
| Title 3 | 20 / 25 | Semibold | −0.01 em |
| Headline | 17 / 22 | Semibold | 0 |
| Body | 17 / 22 | Regular | 0 |
| Callout | 16 / 21 | Regular | 0 |
| Subhead | 15 / 20 | Regular | 0 |
| Footnote | 13 / 18 | Regular | 0 |
| Caption 1 | 12 / 16 | Regular | +0.01 em |
| Caption 2 | 11 / 13 | Regular | +0.02 em |

On the Mac body is 13 pt and nothing is under 10. On a phone nothing is under 11.

## Rules

- **Dynamic Type always.** A size that doesn't scale is a defect.
- Hierarchy comes from weight and size, not from more color. Three sizes on a screen are usually enough.
- Large type is tight, small type is open. No tracking at all in Arabic, Persian or CJK.
- Never Thin, Light or Ultralight for text that is read.
- Sentence case, for titles and buttons too. No all-caps section headers.
- Numbers that change (time, battery, progress) use tabular figures.
- Left aligned (leading). Centered only for a short title in an empty state or a dialog.
- A label wraps before it shrinks, and shrinks before it is cut.

## Text size (Dynamic Type)

- Every size scales: `rem` in CSS, text styles in SwiftUI, `sp` in Compose, the app's text scale in QML.
- Rows grow in height. No fixed heights around text.
- Test at the smallest and at 200%. From about 135% on, put a row's trailing value under its title.

- Bold Text (iOS), font weight adjustment (Android 12+): every weight goes up one step.

## Optical sizes

San Francisco has two cuts: **Text** under 20 pt, open and sturdy, and **Display** from 20 pt, tighter. The system switches by itself. With another font do it by hand: tracking from the
table above, and a font with an optical size axis (Inter 4 and later has one) set to the size.

## Which font

`-apple-system, BlinkMacSystemFont` gets San Francisco where it's allowed: on Apple's devices. Never ship the file. Elsewhere keep the app's own typeface; the scale above is what gives the feel, not the letters.
