<!-- 261211_code -->
<!-- 261211_documentation -->

# 024: Code review, part 3: Rules

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, game rules

## The goal

The third slice of the code review (see [chapter 023](023-code-review-data.md)) covers `src/Rules/`: the card battle's match, opponent and keywords, and the dungeon's floors, their file format, their registry and the map editor's model of them. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **The side letters are named once.** The string `"NESW"` was written out eleven times across `DungeonFloor`, `FloorEditor`, `FloorDocumentJson` and `LegacyFloorFile`, and six places turned a letter back into a side by hand. `FloorOptions.SideLetters` and the new `FloorOptions.SideOf(char)` now do it, beside the existing `FloorOptions.Letter(Facing)`.
- **The one-way doors are named once.** The same `switch` from a direction to its one-way door was in `DungeonFloor.CanStep`, `FloorEditor.OneWayTile` and `FloorEditor.EdgeMatchesOneWay`. It is now `DungeonEdges.OneWayToward(Facing)`, and the two private helpers are gone.
- **Two aliases are gone.** `FloorEditor.Mark` only called `DungeonEdgeMark.Of`, and `FloorEditor.EdgeCharacter` only called `_legend.CharFor`; their callers now call those directly. `FloorDocument.Validate`'s bounds check for an object uses its own `InFloor`.
- **Less allocation in hot or repeated code.** `HandSort.Rank` copied the rarity list for every comparison of a sort; it now searches the list in place. The map editor's flood fill made a new array of the four neighbour steps for every cell it visited; it now uses one static array. `FloorDocument.ToJson` made new `JsonSerializerOptions` for every string it wrote, which .NET advises against; the options are now made once.
- **Every private member has XML documentation.** About seventy private and internal members of the floor code, `Match`, `Campaign`, `Keywords`, `RuleData`, `SimpleOpponent` and `HandSort` had a `//` comment or nothing. They now have summaries and `<param>`, `<returns>` and `<exception>` tags, and `Match.AdvanceOpponentOpeningPhase` has its missing `<returns>`. `SimpleOpponent.Score`'s parameter `c` is now `card`.
- **New test.** `SidesAndTheirLettersMatchBothWays` checks that each side has one letter and each letter one side, that other letters name no side, and that each one-way door opens for the way its name says. `TheHandSortUsesTheLeadingKeyThenNameThenTheRest` now also checks that a rarity missing from the list ranks with a card that has none.

## Decisions and trade-offs

- **Decision:** a few members are used only by the tests: `DungeonFloor.FloorIdAt` and `CeilingIdAt`, `FloorDocument.CellTileId` and `EdgeTileId`, `EditorTool.Flip`, `FloorOptions.WithChoice` and `Match.EndShardPhase`. They stay. They are small, read-only or rule-level entry points, and about thirty checks in the tests use them to check floors and phases without a screen; taking them out would make those tests reach into the grids by hand.
- **Decision:** the dungeon's own torch-light code turns a letter into a step (`'N' => (0f, -1f)` and so on) and is left as it is: it is one place, and it reads clearly.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 461 of 461 (460 before, plus the new test) on 2026-12-11. The game was not launched, because nothing on screen changed: every change gives the same results for the floors and cards the game has.

## What's next

The next slice, `src/Scenes/`.
