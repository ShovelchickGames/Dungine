<!-- 261207_code -->
<!-- 261207_documentation -->

# 015: Intro hotspots, session modes and key tooltips

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Startup screens, debug and design modes, Dungeon Crawler Map Editor

## The goal

The owner asked that the map editor's key tooltip name the door the key opens, that the two startup screens skip only when a particular spot is clicked, and that debug and design modes be switched on by clicking on those screens instead of by marker files.

## What we did

- Key tooltip: a key cell's tooltip gains `OPENS DOOR x, y SIDE` (`info.opens` in the editor JSON), or `OPENS DOOR NONE` while the key has no door. The side is the one of the door's own cell, as the floor file stores it.
- The startup screens are the two images of `StudioLogoScene`. `Game/StudioLogo/StudioLogo.json` gains `hotspots`: rectangles in the image's own pixels, each with an `action` of `skip`, `debug` or `design`. A plain click does nothing; clicks are ignored while an image slides.
- `GameData.DebugMode` and `DesignMode` are now settable flags, off at start, lasting until exit and never saved. The marker-file checks, the csproj entries, the start-up diagnostics and the docs about the files are gone; old marker files are ignored.
- Tests: hotspot hit-testing, flags starting off despite marker files, and the key tooltip.

## Assumptions

- Space, Enter and the Start button (`Game/Input.json`) still skip.
- The animated `StudioIntroScene` (SGIntro) is not in `Game/Flow.json`, so it is unreachable and still skips on any click. The flow was not changed.
- Rectangles were estimated by viewing the images: ponytail (logo) x495 y115 70x125; shovel head (logo) x570 y830 120x145; left torch (Powered by Dungine) x240 y275 95x320; right torch x1335 y280 95x320. Adjust them in the JSON.
- Mode clicks do not skip the screen.
