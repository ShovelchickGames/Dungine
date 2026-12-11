<!-- 261211_code -->
<!-- 261211_documentation -->

# 010: Swinging doors

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering, map editor, gameplay

## The goal

When the party walks forward through a door, the door swings open first. Whether it swings away from the party or toward it is an option of the door, set in the map editor.

## What we did

- **The swing.** A forward step into a visible two-way door that the party can open (not a locked one) no longer takes the step at once. The door swings open over `doorOpenSeconds` (0.5), to `doorOpenDegrees` (85), easing in and out, and then the party steps through. The doorway shows the squares beyond while the leaves swing. A door that closes itself behind the party is not drawn; turn round and it is shut. A step back, to the side, or through a door the party is not facing is unchanged, and `doorOpenSeconds` of 0 turns the swing off.
- **How it is drawn.** The door picture is cut, when the swing starts, into its frame and its leaves (`DoorPieces` in `src/Scenes/DoorArt.cs`). The wall is drawn in three strips round the doorway so the squares beyond show through, then the frame, and each leaf as a quad turned about its hinge in the view's own perspective (`DungeonViewGeometry`, `AddSwingingDoor`). A leaf that swings away is drawn before the wall so the wall hides what is not in the doorway, and one that swings toward the party after it, stopping 0.2 cells short of the party's eye. Writing on a door swings with it.
- **How a picture is taken apart.** Each door picture has a `.json` file beside it (`OakDoor_C.json`): `leaves` (1 or 2), the `hinge` side of a single door, and the thickness of the frame. A double door hinges at its outer edges, so both leaves open.
- **The option.** The door options in the map editor's right column have two new tick boxes under the torches, "Opens inward" and "Opens outward", for the door face being edited. Inward is into the square the face is seen from, outward away from it. Neither ticked leaves the door to the party: it swings away from them. The choice is saved as `opens` in the `doorDetails` object of the floor file. If the party's own face has none, the face on the other side of the door is read, turned round. Ticking a ticked box clears it.

## Decisions and trade-offs

- **Decision:** the option is per face, like the torches and writing, not per door, so it fits the file format as it is. The party's own face wins.
- **Decision:** only a door straight ahead swings; the view of a door beside the party is unchanged.
- **Trade-off:** a door that swings toward the party stops after about 50 degrees, because a full swing would pass through the party's eye. The door is not drawn open behind the party after the step.
- **Trade-off:** the squares beyond show through the doorway, but a door's own torches stay where they are, on the wall.

## Pictures and attachments

`assets/010-swinging-doors/`: `oak-away.png`, `oak-toward.png` and `steel-away.png` show the swing at 0, 0.12, 0.25, 0.38 and 0.49 seconds, drawn off screen.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all tests, including new ones for saving the option, choosing the swing, the pieces of the swinging door and the shape files. I drew the swing off screen and looked at it; I have not yet pressed the keys in the running game, or clicked the new tick boxes in the editor.

## What's next

The owner checks the swing in the game, and the "Opens inward" and "Opens outward" boxes in the editor. The doors at the start of Floor 1 are the ones to try.
