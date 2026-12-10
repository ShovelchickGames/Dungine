<!-- 261210_code -->
<!-- 261210_documentation -->

# 019 · The dungeon view fills the window's height

- **Date** 2026-12-10
- **Status** Done
- **Area** Dungeon Crawler

## The goal

The owner asked for the dungeon view to be as tall as the window, scaled correctly, and still centred.

## What we did

- The view's area is now worked out from the window's size, not from the 1280 x 720 design area: as tall as the window and as wide as its shape allows (the ratio of `width` to `height` in `DungeonCrawlerUI.json`, 832 : 520), centred. If the window is too narrow for that width, the view is as wide as the window and centred vertically, with the same shape.
- The frame round the view, the 3D drawing and the Design Mode click in the view's upper-left corner all use that same area. The corner's size (`editorCorner`) scales with the view's height.
- The view's `x` and `y` are gone from the settings, as nothing uses them. Its `width` and `height` now only give the shape.
- The map, hidden for now, still uses the design area, which is placed against the window's top-right corner.
- The pure rule is `DungeonLayout.ViewArea`, with tests for full height, centring, the 1.6 ratio and a window too narrow.

## Decisions and trade-offs

- **Decision:** the view fills the window's height with no margin, so its frame touches the window's top and bottom edges.
- **Decision:** the map's design-area position is kept, so turning it on later needs no new settings.

## Verification

- `dotnet build src/Dungine.slnx`: succeeded, 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: all 374 tests pass.
- The scene was drawn offscreen at 1280 x 720, 1920 x 1080 and 500 x 900: the view fills the height and is centred in the first two, and in the narrow one it is as wide as the window and centred vertically. The game itself was not run on the desktop.

## What's next

Look at it in a real window, and decide where the map goes when it returns.
