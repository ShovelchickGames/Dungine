<!-- 261211_code -->
<!-- 261211_documentation -->

# 007: Door pictures A to F

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** content

## The goal

Name the double doors `C`, make a mirrored single door as `B`, and add three versions with a keyhole beside the handle as `D`, `E` and `F`. This replaces the names from [chapter 006](006-door-a-and-b.md).

## What we did

Each door, oak and steel, now comes in six pictures in `src/AppData/DungeonCrawler/Asset/`:

| Letter | What it is |
| --- | --- |
| A | A single door, hinges on the left and the handle on the right. |
| B | A mirrored: hinges on the right and the handle on the left. |
| C | The double door (the old `_B` of chapter 006). The game draws this one. |
| D | A with a keyhole beside the handle. |
| E | B with a keyhole beside the handle. |
| F | C with a keyhole beside the handle, on the right leaf. |

The keyhole is an iron plate with four rivets and a keyhole, on the inner side of the handle, level with it. On the steel door it sits just above the strap that runs to the handle. The settings, the default in `Settings.cs` and the `door.oak` and `door.steel` tiles name `C`.

All twelve pictures come from one recipe, so they share the same frames, and `A`, `B` and `C` are the same as the pictures of chapters 005 and 006.

## Decisions and trade-offs

- **Decision:** "the other side" means the whole door is mirrored, hinges as well, so the door swings the other way.
- **Decision:** the keyhole goes toward the door's middle, beside the handle, so on `F` it is on the outer side of the right leaf's handle.
- **Trade-off:** the keyhole is drawn, not painted from a photograph, so it is simpler than the hinges and ring.

## Pictures and attachments

`assets/007-door-letters/sheet_oak.png` and `sheet_steel.png` show A to F side by side.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests. I looked at the six pictures of each door, not at the doors in the game.

## What's next

The owner picks which letter the game uses, or asks for a way to choose a version per door.
