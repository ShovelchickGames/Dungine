<!-- 261208_code -->
<!-- 261208_documentation -->

# 026: A mini-map and smaller controls

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** map editor, data, docs

## The goal

The owner asked for four changes to the map editor: smaller floor controls, black with white text and not bold; SAVE moved into their row, greyed out until there is something to save and then light green; CLOSE styled like SAVE; and a mini-map above the controls that shows the whole floor and where the zoomed grid is.

## What we did

- The left column is now, from the top: the mini-map, the row "+", floor box, "-", SAVE, the floor list when open, the message and CLOSE.
- The floor box, SAVE and CLOSE are the same size. The row is 3% of the window's height, down from 4%.
- A new `Game/Fonts/ControlFont.json` (regular weight) and the new colours are settings in `DungeonCrawlerMapEditor.json`. `buttonWidthFraction`, `buttonHeightFraction` and the "NOTHING TO SAVE" message are gone, since a grey SAVE cannot be clicked.
- The mini-map draws the floor with the grid's own drawing code, and `MapEditorView.AreaIn` gives the outline of the zoomed part.
- A question box's buttons now lighten under the pointer; a condition had stopped them from ever doing so.

## Decisions and trade-offs

- **Decision:** the request said SAVE goes right of the "+" button; it went right of "-", the right-hand button of the row.
- **Decision:** the mini-map shows the whole 32x32 grid, with a smaller floor centred as on the main grid, so the outline matches. It has no grid lines, and clicking it does nothing.
- **Decision:** whether there is something to save is checked after a click or typing, not every frame.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors and `dotnet test src/Dungine.slnx` passed all 336 tests. The editor was drawn offscreen from a copy of the data, unchanged, changed, zoomed and with the list open, and the pictures were looked at.

## What's next

Nothing.
