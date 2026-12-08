<!-- 261208_code -->
<!-- 261208_documentation -->

# 034: Quick taps and the entrance boxes

- **Date:** 2026-12-08
- **Status:** Awaiting the owner's check
- **Area:** Input, map editor

## The goal

The owner could hardly tick the entrance's boxes: one took several tries and the others never ticked.

## What we did

- The game now remembers each press of the left button from the system's events, as well as reading the button once an update.
- The words beside an entrance box tick it too.
- With `QOTD_DIAGNOSTICS` set, the editor logs where each click landed.

## Decisions and trade-offs

Simulated clicks ticked all four boxes, and the window's size matched the drawing area, so the boxes' code and layout were not at fault. A press that starts and ends between two updates, which a trackpad tap can do, was shown to be invisible to the old reading. That this is what the owner hit is likely but not proven.

## Verification

The solution built with no warnings and the 360 tests passed. A pushed press and release within one update was seen by the new code and not by the old. Real clicks by hand were not made: control of the app was not granted.
