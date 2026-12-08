<!-- 261207_code -->
<!-- 261207_documentation -->

# 009: Map editor grid numbers

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, grid

## The goal

The owner asked for small numbers on all sides of the grid, so a cell's location is easy to read.

## What we did

- Column numbers run along the top and bottom of the grid, row numbers along the left and right.
- A strip of `gridNumberMargin` pixels (16) on each side of the grid holds them. The grid shrinks by that much (a 24-cell grid in the 1440x920 window is about 36 pixels a cell), and the yellow columns stop at the strips.
- `gridNumberTextFraction` and `gridNumberColor` set the size and colour; all three are in `DungeonCrawlerMapEditor.json`.

## Assumptions

- Numbers are 0-based, counted from the floor's top left, so they match the "CELL x, y" of the cell information. A floor smaller than the grid is centred and only its own cells are numbered; with no floor loaded the grid's own cells are numbered.

## Verification

`dotnet build` and `dotnet test`: 0 warnings, 315 tests pass. A new test checks the strips fit in the window and leave room for two digits. The drawing itself was not looked at on screen.
