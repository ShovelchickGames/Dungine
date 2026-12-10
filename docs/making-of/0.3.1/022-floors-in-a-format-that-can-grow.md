<!-- 261210_code -->
<!-- 261210_documentation -->

# 022 · Floors in a format that can grow

- **Date** 2026-12-10
- **Status** Done, awaiting a look on screen
- **Area** Dungeon Crawler, data format, map editor

## The goal

Dungeons are going to have many kinds of walls, floors and ceilings, and a great many items: signs, lights, combats and more. The old floor file could not carry that. It was one grid of characters (cells at the odd positions, edges between them), so it ran out of letters; it could not hold two items on one cell; it had no ceiling; and it had no version, so a later change would have broken every file with nothing to tell old from new. The owner asked for a format that can be built on, with a converter so older files still load.

## What we did

- **A registry in AppData.** `src/AppData/DungeonCrawler/Registry/Tiles.json` and `Objects.json` list everything a floor can be made of, each with a stable string id. Tiles have a layer (`floor`, `ceiling`, `wall`, `door`), a texture name and a behaviour that maps to the existing `DungeonCell` and `DungeonEdge` enums: `floor.dirt.a` to `d`, `floor.rock`, `floor.dark`, `floor.stairs.down` and the rest of the old cell kinds, `wall.stone.a` to `d`, `door.arched`, `door.oak`, `door.steel`, the one-way doors, and `ceiling.stone`. Objects (`torch`, `sign`, `combat`, `message`, `comment`, `magicSeal`, `rotator`, `specialEvent`, `key`, `warp`, `hiddenDoor`) each say whether they sit on a cell or on a side, and list their properties with types. `src/Rules/FloorRegistry.cs` reads every file in the folder; a duplicate id, a glyph used twice or a tile with a behaviour its layer cannot have is an error naming the file.
- **Floor file version 2** (`FloorDocument`, `src/Rules/FloorDocument*.cs`). A floor has a `version`, its size and entrance, three grids (`floor`: one character per cell; `ceiling`: the same, optional; `edges`: the old `2h+1` by `2w+1` shape, so walls and doors stay between cells), a `legend` for each grid that maps characters to registry ids, and a list of `objects`. Every cell can have its own floor and ceiling, every edge its own wall or door, and a cell can hold any number of objects, each with only its own properties. Rows and objects are one to a line, so a diff shows what moved.
- **Reading both versions.** A file with no `version` is read as the first format (`LegacyFloorFile`) and converted in memory: its characters become the grids with legends, and its notes, warps and hidden doors become objects. Saving always writes version 2. `Floor01.json` was converted by that same converter, so what loads is what the old file described.
- **Validation is generic.** An object is checked against its type in the registry: the type exists, it is on a cell or a side as its placement says, it has exactly the properties the type lists, each of the right kind, the required ones are there, and a `unique` type appears once per cell or side. A few types add their own rule (a key must be on a key cell and open a door; a warp must join two cells that are not rock). Errors name the file, as before.
- **`DungeonFloor` keeps its public API** (`CellAt`, `EdgeToward`, `FloorStyleAt`, `WallStyleAt`, `DoorStyleAt`, `CombatAt`, `MessageAt`, `HasTorch`, `LightAt`, `KeyOpens`, `WarpFrom`, `ExitSignAt` and the rest) and now looks everything up through the registry. New accessors: `FloorIdAt`, `CeilingIdAt`, `ObjectsAt` and `Objects`.
- **The editor reads and writes the new model.** `FloorEditor` works on the grids and the objects. It still presents the same options (`CellMarks`), so the map editor screen needed no change. Objects it has no option for, such as a sign, are kept as they are through editing and saving, and go with their cell when it is cleared. The ceiling layer is kept too.

## Decisions and trade-offs

- **Decision:** each grid has its own legend (`legend.floor`, `legend.ceiling`, `legend.edges`) instead of one legend for the whole floor. One legend would have forced a new character for every clash: `d` is a dirt floor and an arched door, `D` is a stair and a stone wall. Per-grid tables keep the usual characters and still belong to the floor, so a file reads without outside help.
- **Decision:** the start stays a field of the floor (`start`), with the `allowExit` and exit-sign settings, rather than becoming an object: there is exactly one, and the editor treats it that way.
- **Decision:** a hidden door is a `hiddenDoor` object on the side of a cell, so every flag that used to be a separate list is now an object.
- **Decision:** `FloorRegistry.Default` reads the registry beside the running game, for code that has no `GameData` at hand (tests, in-memory floors). The game and the editor pass the registry of their own data.
- **Not done:** the registry names textures, but the first-person view still takes its pictures from `view` in `DungeonCrawlerUI.json`. Ceilings and signs are stored and read, not drawn. Both are the next step, and need no change to the file format.

## Verification

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: all 392 tests pass. New ones (`FloorFormatTests`) cover the registry, converting a first-format floor to version 2, saving it and reading it back, a floor that mixes floors, ceilings and walls cell by cell, the editor keeping a ceiling, files that name something the registry lacks, and the shipped `Floor01.json` loading and writing back byte for byte. The older floor, editor and library tests were moved to the new model.
- Not seen on screen: the dungeon and the map editor opened from the new `Floor01.json`. The game was not launched in this session.

## What's next

Draw ceilings and the tiles' own textures from the registry, draw signs, then add the first new walls, floors and items by adding lines to the registry.
