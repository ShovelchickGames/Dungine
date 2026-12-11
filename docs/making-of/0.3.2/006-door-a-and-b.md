<!-- 261211_code -->
<!-- 261211_documentation -->

# 006: Door pictures A and B

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** content, rendering

## The goal

Keep the double doors from [chapter 005](005-redrawn-doors.md), name them `_B`, and add a single-door version of each as `_A`.

## What we did

- `OakDoor.png` and `SteelDoor.png` became `OakDoor_B.png` and `SteelDoor_B.png`. The game still draws these: `oakDoorTexture` and `steelDoorTexture` in `DungeonCrawlerUI.json`, the defaults in `src/Data/Settings.cs`, and the `texture` of `door.oak` and `door.steel` in `Tiles.json` (the editor's palette loads that name) all name `_B`.
- `OakDoor_A.png` and `SteelDoor_A.png` are new: one leaf of the same door, a little wider than the old door, with the same wooden or steel frame. They are about 560 pixels wide. Nothing uses them yet.

## Decisions and trade-offs

- **Decision:** `_B` stays in use, because it is the one that was liked.
- **To use `_A`:** change those same three places to `_A`. A door that narrow is the "skinny" shape from before, so `FitToWall` makes it about half the wall wide.

## Pictures and attachments

`assets/006-door-a-and-b/single-doors-a.png` shows the two `_A` doors.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests. I looked at the `_A` pictures but did not draw them in the game or look at the running game.

## What's next

The owner picks which door set the game uses, or asks for a way to choose one door per tile.
