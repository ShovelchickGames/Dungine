<!-- 261211_code -->
<!-- 261211_documentation -->

# 014: Graphics style slider

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** dungeon screen, AppData, preferences

## The goal

The Options window's smooth movement tick box becomes a slider with three stops, left to right: Classic (moves and door openings are instant; torch animation is 3 frames a second and all torches are in step), Classic + (everything at 15 frames a second) and Modern (everything aims for 60).

## What we did

- The stops are data: `overlays.options.styles` in `DungeonCrawlerUI.json`, each with a `name`, `framesPerSecond`, `smooth` and `syncTorches`, and `defaultStyle`. The old `movement.mode` is gone; `movement` now only holds the step and turn durations.
- The view's animation clock is the time rounded down to a whole frame of the style's rate (`_frameTime`). The torch flames, the wall light, the exit sign, a door's swing and a step or turn all read it, so they change only that many times a second. The game itself still draws every frame it can.
- Classic: `smooth` is off, so steps, turns and door openings happen at once. `syncTorches` gives every torch the same seed, so they flame and flicker together.
- The slider is a track with a notch and a name at each stop and a knob on the chosen one. A click anywhere on it, or a drag, picks the nearest stop. The choice is saved by name as `DungeonStyle` in `preferences.json`, replacing the tick box's `SmoothMovement` (which is now ignored).
- Classic is the default until the player moves the slider, as the old setting was `step`.

## Decisions and trade-offs

- **Decision:** the frame rate is applied to what the view animates, not to the game loop, so input stays responsive even in Classic.
- **Decision:** a style is a row of data, so a fourth stop is one more line in the file.
- **Decision:** the default is Classic, so by default torches now flicker at 3 fps in step. Change `defaultStyle` to change that.

## Verification

`dotnet test src/Dungine.slnx` passes (449), including tests of the shipped stops, the saved style, and the frame-rate stepping of a move. The window was drawn off screen and checked in a picture. Not yet checked by the owner on screen.

## What's next

See how the three stops feel, then tune the rates and the default.
