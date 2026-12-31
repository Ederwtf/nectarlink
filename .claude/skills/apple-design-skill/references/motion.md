# 8. Motion and interaction

Motion explains where something came from and where it went. If it explains nothing, take it out.

## Springs

Two numbers, *damping* and *response* (seconds), and never a fixed duration for something that moves:

| Use | Damping | Response |
|---|---|---|
| Default: menus, fades with a move, pages | 1.0 | 0.35 |
| Sheet, drawer | 0.8–0.9 | 0.3–0.4 |
| Switch knob, press, chip | 0.7–0.85 | 0.25 |
| Thrown with a finger | 0.8 | 0.4 |

To other systems, with mass 1: `stiffness = (2π / response)²`, `dampingRatio = damping`, and where the damping *coefficient* is asked for, `4π · damping / response`.

Bounce only if the finger gave it momentum. A menu that opens from a click doesn't bounce.

## Response

- Feedback on **pointer down**, not on release: scale 0.97 with a faint glow on glass, or a darker fill in a list, within 100 ms.
- A drag follows the finger one to one from where it was grabbed. After it passes about 10 px it stays a drag.
- Past the end, resistance: `offset = (1 − 1 / (x · 0.55 / d + 1)) · d`.
- On release, hand the finger's speed to the spring, and pick the target from where it *would* land: `v / 1000 · r / (1 − r)` with `r = 0.998` and v in px/s.

## Interruption

- Everything can be grabbed or reversed mid-way, and starts from where it *is*, with the speed it *has*.
- Never lock input until an animation ends.

## Paths

- What came from the bottom leaves by the bottom. What grew from a button shrinks into that button.
- Leaving is faster than coming: about two thirds of the time.
- Morph when it's the same thing in another shape: button → menu, chip → card, a pill → a panel. Two glass shapes that come close flow into one, and part again.
- A sheet rises from below with a spring, and follows the finger back down. Crossfade when it's another thing.

## Limits

- Move `transform` and `opacity`. Not width, height or position in a list, except where the platform does it itself.
- One thing moves at a time, or things move together as one. Stagger at most four, 20 ms apart.
- Something seen a hundred times a day (a shortcut, a palette) doesn't animate.

## Reduced motion

One switch in one place decides for the whole app. No travel, no scale, no lens: a 120–200 ms fade that still says what changed. Follow the system's setting, and battery saver.
