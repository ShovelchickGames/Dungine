<!-- 261210_code -->
<!-- 261210_documentation -->

# 020 · The dungeon view moves to the right

- **Date** 2026-12-10
- **Status** Done
- **Area** Dungeon Crawler

## The goal

The owner asked for the dungeon view to move to the far right of the Dungeon Crawler window, leaving the space on the left for controls.

## What we did

- The view is still as tall as the window and keeps its shape (832 : 520, a ratio of 1.6), but it now sits flush against the window's right edge instead of being centred across it. At 1280 x 720 it is 1152 x 720 starting at x = 128, and at 1920 x 1080 it is 1728 x 1080 starting at x = 192.
- If the window is too narrow for the full-height width, the view is as wide as the window and centred vertically, as before. Its right edge is still the window's right edge.
- The rule is still `DungeonLayout.ViewArea`. The frame round the view, the 3D drawing and the Design Mode click in the view's upper-left corner all use that same area, so the click corner moved with the view.
- The doc comments that said "centred" now say the view is against the right edge.

## Decisions and trade-offs

- **Decision:** the space on the left of the view is reserved for controls. Nothing is drawn there yet, so for now it shows the screen's background colour.
- **Decision:** the map, hidden for now, keeps its design-area position at the window's top-right, so it will overlap the view if it is turned on. Where it goes is for a later step.

## Verification

- `dotnet build src/Dungine.slnx`: succeeded, 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: all 377 tests pass.
- The scene was drawn offscreen at 1920 x 1080 and 1280 x 720: the view's frame runs the window's full height and touches its right edge, starting at x = 192 and x = 128, and the left of the window is bare. The game itself was not run on the desktop.
- Tests cover the view flush right at 1280 x 720, 1920 x 1080 and 1500 x 500, a window too narrow for the full-height width, and a window with no size.

## What's next

Decide what the controls on the left are, and where the map goes when it returns.
