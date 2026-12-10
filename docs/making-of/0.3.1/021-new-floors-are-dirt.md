<!-- 261210_code -->
<!-- 261210_documentation -->

# 021 · New floors are filled with dirt

- **Date** 2026-12-10
- **Status** Done, awaiting a look on screen
- **Area** Dungeon Crawler, map editor

## The goal

The owner asked that when an empty floor is created, its floor use the four dirt floor images in random order.

## What we did

- A floor's `map` now has four more cell characters, `a` to `d`: an open floor drawn with `DirtFloor_A` to `DirtFloor_D`. They behave exactly like the plain space floor everywhere else.
- `FloorLibrary.Blank` fills every cell with a random one of the four, so every new floor (the first floor, and a floor inserted with the editor's "+") starts as mixed dirt.
- `view.dirtFloorTextures` in `DungeonCrawlerUI.json` names the four images. The first-person view draws each floor cell with its picture, one repeat to a cell, in correct perspective and with the same fog as the walls. A plain space floor is still the flat colour, so older floors look as before.
- In the map editor, a cell that becomes open floor on a floor that already has dirt gets a random dirt style too, so a floor stays of a piece.

## Decisions and trade-offs

- **Decision:** the style is stored in the map's cell character, as walls do, so no new file section is needed. A hand-written floor can use `a` to `d` as well.
- **Decision:** existing floors are not changed; only newly created ones are filled.

## Verification

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: all 379 tests pass, including new ones that a blank floor is all dirt in more than one style. Two older tests were adjusted to ignore which dirt letter a cell has.
- Not yet seen on screen: the dirt in the first-person view (its brightness and tiling).

## What's next

Look at a new floor in a real window, and decide whether the shipped floors should be repainted with dirt.
