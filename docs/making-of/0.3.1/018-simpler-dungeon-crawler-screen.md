<!-- 261210_code -->
<!-- 261210_documentation -->

# 018 · A simpler Dungeon Crawler screen

- **Date** 2026-12-10
- **Status** In progress
- **Area** Dungeon Crawler

## The goal

The owner asked for the Dungeon Crawler screen to show only the view of the dungeon, centred across the window. The map is kept for later use but no longer depends on debug mode.

## What we did

- Removed the party portraits, the facing compass and the message log, with their settings records, their entries in `DungeonCrawlerUI.json`, the on-screen words (`text`), the fight's won/lost lines and the text colours that only they used.
- Moved the view to x 224 of the 1280-wide design area, so it is centred.
- Renamed the debug map to the map (`map` in the settings, `DungeonMapSettings`). A new `showMap` setting, currently `false`, decides whether it is drawn; debug mode no longer matters. When on, it sits in the top-right corner.

## Decisions and trade-offs

- **Decision:** the map is hidden by a setting, not removed, so turning it back on is a one-word change.
- **Decision:** with the log gone, messages from signs on the floor still show on their boards in the view, but no longer repeat as text.

## Verification

- `dotnet build src/Dungine.slnx`: succeeded, 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: the first run had 4 failures, because an edit to `DungeonCrawlerUI.json` had overwritten the start of the `exitSign` block with the `combat` block. After restoring `exitSign` and adding the `showMap` and `map` entries, all 369 tests pass.
- The screen was drawn offscreen to a 1280 x 720 picture with the shipped settings: only the view shows, framed and centred horizontally (x 224 to 1056), with no map, party, compass, log or text. The game was not clicked through on the desktop to reach the screen, and the map with `showMap` on was not looked at.

## What's next

Check the screen on the Mac, then decide where the map goes when it returns.
