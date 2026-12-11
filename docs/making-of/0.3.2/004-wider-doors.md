<!-- 261211_code -->
<!-- 261211_documentation -->

# 004: Wider oak and steel doors

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering

## The goal

The oak and steel doors looked too skinny in the dungeon view. Give them better proportions.

## What we did

`DoorArt.FitToWall` squeezed the tall door picture (887×1774, half as wide as tall) into 76% of the wall's width. It now covers 92% of the width and the same 89% of the height, so the door fills its doorway instead of standing in a wide margin of stone. The two sizes are named constants (`FittedWidth`, `FittedHeight`).

## Decisions and trade-offs

- **Decision:** I read "too skinny" as "too narrow in the wall" and widened the door to fill the cell. The perspective itself (side doors seen at an angle) was already right.
- **Trade-off:** the picture is stretched wider than it was painted, so the ring and hinges look a little broad. Painting a wider door picture would fix that.

## Pictures and attachments

Before and after, standing in front of the oak door at 6,21 and the steel door at 0,26 on Floor 1: `assets/004-wider-doors/` (`oak-before.png`, `oak-after.png`, `steel-before.png`, `steel-after.png`).

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests. I drew the scene off screen to the pictures above and looked at them; I did not look at the running game.

## What's next

The owner checks the width. Then the door frames, which are painted into the pictures.
