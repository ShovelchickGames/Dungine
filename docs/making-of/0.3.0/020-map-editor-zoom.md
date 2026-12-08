<!-- 261208_code -->
<!-- 261208_documentation -->

# 020: Zooming the grid

- **Date:** 2026-12-08
- **Status:** Done, except the check on screen
- **Area:** tooling

## The goal

The owner asked for the mouse wheel to zoom the map editor's grid: forward in, back out, down to 8×8.

## What we did

- `MapEditorView` (new) holds which cells are on screen; drawing, clicking and the edge numbers follow it.
- `zoomMinCells` (8) and `zoomStepCells` (4) are in the editor's settings.
- Lines and doors grow with the cells, and what is out of view is clipped at the grid's edge.

## Decisions and trade-offs

- **Decision:** the square under the pointer stays under it, so zooming is also how to move around. There is no drag to pan.
- The option icons stay the size they are at 32×32.

## Verification

`dotnet test`: all 334 tests passed. The editor was drawn off screen to pictures, full and at 8×8, and they looked right. The wheel has not been tried by hand.

## What's next

The owner tries it.
