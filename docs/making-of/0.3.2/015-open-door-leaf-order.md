<!-- 261211_code -->
<!-- 261211_documentation -->

# 015: Open door leaves in the right order

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering

## The goal

Fix what the owner saw with an open wooden door: standing beside it, a small wooden door showed over the big open leaf.

## What we did

- **The cause.** The small door was not a closed door. It was the second leaf of the same open double door. In a side wall the two leaves swing out one behind the other, and the leaf at the far end was drawn after the near one, so it covered it.
- **The fix.** In `AddSwingingDoor` (`DungeonViewGeometry.cs`) the leaves of a door are now drawn the farther first, for doors that swing away and toward alike.
- **A test.** `TheFartherLeafOfASideDoorIsDrawnFirst` checks that the leaf drawn first is the smaller on screen, both ways of swinging.

## Decisions and trade-offs

- **Decision:** sort by each leaf's depth in the view, not by its number, because which leaf is nearer depends on where the party stands.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 451 tests. I drew off screen the view from beside the opened oak door, as in the owner's picture, before and after: the near leaf now covers the far one. I have not yet pressed the keys in the running game.

## What's next

The owner checks the open doors in the game again.
