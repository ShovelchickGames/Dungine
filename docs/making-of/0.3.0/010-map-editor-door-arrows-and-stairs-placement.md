<!-- 261207_code -->
<!-- 261207_documentation -->

# 010: Map editor door arrows, centred boxes and stairs beside doors

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, options panel and door art

## The goal

The owner asked for one-way door arrows in the style of the two-way ones, compass tick boxes centred with their icons, the stairs up right of the hidden two-way door and the stairs down right of the hidden one-way door.

## What we did

- A one-way door's line is as long as a two-way door's (`twoWayLength`) with the same arrowhead, at one end. `oneWayLength` is gone from the settings, the JSON and the test. This changes the grid as well as the icons.
- Slots of a compass block are whole pixels, and a tick box is the same parity as its icon, so the north and south boxes sit exactly over and under the icon and the west and east boxes level with it. The row of blocks is centred in the options area.
- The stairs up icon stands in the middle line, right of the hidden two-way door block; the stairs down likewise beside the hidden one-way door block. Their own line is gone, so the options take one line fewer.

## Assumptions

- "Centred" means the boxes are centred on the icon and the row of blocks is centred in the panel; the two block rows keep their usual two blocks across.

## Verification

`dotnet build` and `dotnet test`: 0 warnings, 316 tests pass, with new checks for the stairs' places and the box centring. The drawing was not looked at on screen.
