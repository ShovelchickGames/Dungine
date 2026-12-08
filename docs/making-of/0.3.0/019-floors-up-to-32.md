<!-- 261208_code -->
<!-- 261208_documentation -->

# 019: Floors up to 32×32

- **Date:** 2026-12-08
- **Status:** Done, except the check on screen
- **Area:** content, tooling

## The goal

The largest a dungeon floor can be is 32×32, up from the 24×24 of [0.2.3 chapter 035](../0.2.3/035-floors-up-to-24.md).

## What we did

- `maxFloorSize` in `DungeonCrawler/Dungeon.json` is 32, so the editor's grid is 32×32.
- `blankFloor` is 32×32, and the editor's "+" button now inserts a floor of the largest size (it was a fixed 20×20 in the code).

## Decisions and trade-offs

- **Decision:** new floors are made at the full size, because the editor cannot resize a floor.
- **Decision:** floors that exist keep their size. Floor 1 is still 24×24, centred on the grid.
- The option icons match the grid square, so they are smaller than before.

## Verification

`dotnet test`: all 327 tests passed. The editor was not checked on screen.

## What's next

The owner checks the editor, then mouse-wheel zoom on the grid.
