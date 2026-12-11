<!-- 261211_code -->
<!-- 261211_documentation -->

# 025: Code review, part 4: the dungeon's scenes

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, dungeon crawler

## The goal

`src/Scenes/` is about 15,600 lines, so its review is split by area. This first part (after [chapter 024](024-code-review-rules.md)) covers the dungeon crawler's screen: `DungeonScene` and its Options and overlay parts, the view's geometry, smooth movement and the turn blend, and the painted doors and torches. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **Turning and stepping are named once.** Eight places turned a `Facing` by hand with `(Facing)(((int)facing + n) % 4)`, and four places had the same `switch` from a side to its step of one cell. The new `Facings.Turned` and `Facings.Step` in `src/Rules/Dungeon.cs` now do both, and `DungeonViewGeometry`'s private `Turned` is gone.
- **The far face of a door is named once.** `DungeonFloor` and `DungeonScene` each worked out the same door seen from the cell beyond it. That is now `DungeonEdgeMark.FaceBeyond()`.
- **The squares kept by floor share one helper.** `BeatenOn` and `TakenKeysOf` were the same "find or make the floor's set" code for two dictionaries; `SquaresOn` now serves both, and the dictionary of keys sits with the other fields.
- **No allocation in code that runs very often.** The torch painter made two small arrays for every pixel of every frame of the flame cycle (in `Plate` and `Bands`); the slider picture made an array every frame the Options button was drawn, and the map picture another every frame. They now use constant spans or one static array.
- **Every private method has XML documentation.** About forty private methods in `DungeonScene`, `DungeonMotion`, `DungeonTurnBlend`, `DungeonViewGeometry`, `DoorArt` and `TorchArt` had a `//` comment or nothing; they now have summaries with `<param>` and `<returns>` tags. `DungeonScene.Lit`, which uses nothing of the scene, is now `static`.
- **New tests.** `FacingsTurnRoundAndStepOneCell` checks the turns and that each step agrees with `DungeonPosition.Relative`, and `TheFaceBeyondADoorIsSeenFromTheNextCell` checks the far face and that it leads back.

## Decisions and trade-offs

- **Decision:** `DungeonScene.cs` is still about 1,100 lines, but it is already split into `Options` and `Overlays` parts, and what is left (loading, movement, doors, fights and drawing) is the screen's own work. Splitting it further is left for a change that has a reason of its own.
- **Decision:** the turn blend still makes a two-item array each frame of a turn. A turn lasts a fraction of a second, so it is left as it reads.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 463 of 463 (461 before, plus the two new tests) on 2026-12-11. The game was not launched: every change computes the same values as before, and the torch pictures are painted from the same numbers.

## What's next

The next part of the scenes, the card battle's board.
