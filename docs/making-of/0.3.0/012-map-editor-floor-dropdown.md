<!-- 261207_code -->
<!-- 261207_documentation -->

# 012: Map editor floor dropdown

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, floor chooser

## The goal

The owner asked for the floor chooser to be a dropdown of all available floors, with "+" adding a floor below the chosen one, "-" removing the chosen one while more than one floor exists, and a question before removing.

## What we did

- The two-column floor list with a "+" and "-" on every line is gone. At the top of the left column a bar holds "+", a box showing the floor on the grid, and "-".
- Clicking the box opens a list of every floor, one per line, under it. A click on a name shows that floor (asking first about unsaved edits); a click elsewhere or Esc closes the list. The wheel and a scroll bar scroll a long list, and it opens scrolled to the shown floor.
- "+" asks, then inserts a blank floor below the shown floor. "-" asks (`text.prompt.remove`, "REMOVE {0}? ITS FILE IS DELETED."), then removes the shown floor. With a single floor, "-" is drawn dim and ignored.
- `MapEditorLayout.FloorBar` is new; `FloorList` is one column now; `FloorRow` and the keep-in-view helper are removed. No new settings: `floorRowFraction` and `floorScrollBarFraction` are reused.

## Assumptions

- "+" and "-" act on the floor shown on the grid; they do nothing for a file that could not be read.
- The list covers the left column and the cell tooltip is hidden while it is open.

## Verification

- The floor tests now cover the bar, one-column list, scrolling and keep-in-view. `dotnet build` and `dotnet test`: 316 tests passed, 0 failed.
