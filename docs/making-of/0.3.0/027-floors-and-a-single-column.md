<!-- 261208_code -->
<!-- 261208_documentation -->

# 027: Floors and a single column

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** map editor, dungeon, data, docs

## The goal

The owner asked for bigger, bold, bright white "+" and "-"; "Floor" instead of "Level"; a floor box with no arrow and centred white text; floors numbered from 1 to 99, with floor 0 kept for a possible special floor; a mini-map as wide as "+", box and "-"; and the right column's options moved to the left column.

## What we did

- "+" and "-" are drawn in the bold font at the button's full height (`stepSymbolFraction`). The remove symbol is now a true minus sign, which matches the plus.
- The editor's words, the default floor name, the blank floor and the two floors in the repository say "Floor".
- `Dungeon.json` has `maxFloorNumber`. A floor numbered past it is refused, and "+" says so when floor 99 exists.
- The options for a selected cell are laid out between the floor bar and CLOSE, and their tooltips open to the right of the pointer. In a window too short for them, their lines are packed closer.

## Decisions and trade-offs

- **Decision:** "-" stays bright white when only one floor is left; it no longer lights up under the pointer and does nothing.
- **Decision:** the right column stays, empty, so the grid stays centred.
- **Trade-off:** the narrower mini-map has cells only 4 or 5 pixels wide, so single squares are hard to see.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors and `dotnet test src/Dungine.slnx` passed all 336 tests. The editor was drawn offscreen from a copy of the data, with a cell selected, zoomed and with the list open, and the pictures were looked at.

## What's next

Nothing.
