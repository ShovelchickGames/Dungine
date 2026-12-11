<!-- 261211_code -->
<!-- 261211_documentation -->

# 013: Doors stay open

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering, gameplay

## The goal

A door that the party has opened stays open. (Closing it again may come later.)

## What we did

- **Open doors are remembered.** When the swing ends, the door is kept open for the rest of the visit to the floor, from both of its faces. The party walks through it with no swing. Seen from the far side the same leaves swing the other way (a door that swung away from the party is open toward it from behind), and a door with writing keeps its writing on both sides.
- **Drawn open from anywhere.** `DungeonViewGeometry.Build` now takes all the open doors (`openings`, by face), not just the one swinging. An open door is drawn as its frame and leaves, with the squares beyond showing through the doorway, in the wall straight ahead and in the side walls of a corridor.
- **Where the code is.** `DungeonScene` keeps `_openDoors` by floor and face, and cuts the far face's pieces when the swing finishes (`FinishOpening`). `AddSwingingDoor` in `DungeonViewGeometry.cs` handles front and side faces through a small `WallFrame`.

## Decisions and trade-offs

- **Decision:** open doors are not saved. They are shut again when the scene is made anew (a new game, a load, or coming back from the map editor).
- **Decision:** a door is fully open (`doorOpenDegrees`) once opened; there is no closing yet.
- **Trade-off:** an open door that swings toward the viewer is clipped 0.2 cells short of the eye, as in chapter 010, so a leaf next to the party looks cut by the edge of the screen.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 446 tests, including a new one for an open door in a side wall. I drew off screen the oak door opened and walked through, then looked back at it from behind (open, leaves toward the viewer), and stepped through again with no swing. I have not yet pressed the keys in the running game.

## What's next

The owner checks in the game that the doors stay open. Closing a door, and remembering open doors when saving, are not started.
