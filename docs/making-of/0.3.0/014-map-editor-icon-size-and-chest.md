<!-- 261207_code -->
<!-- 261207_documentation -->

# 014: Map editor icon size, new art and the chest

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, floor format, dungeon view

## The goal

The owner asked for options-panel icons as big as a grid square with a 2px border, smaller compass checkboxes 3px from their icons, a new Chest component, and new art: a zig-zag Magic Seal, spiked Pit and sliding Chute.

## What we did

- `MapEditorLayout.PanelWidgets` now takes the icon side (the grid cell's width), the box side and the box gap. Icon and check widgets are exactly what is drawn; plain lines are one icon high plus padding, left to right, with text boxes taking the rest. Compass blocks are `icon + 2 * (gap + box)` square, centred on the icon.
- Settings in the editor JSON: `iconBorderWidth` (2), `compassBoxSide` (21, 25% under the old 28) and `compassBoxGap` (3). Gold selected and hover outlines are drawn thicker than the border so they show just inside it.
- Chest: `DungeonCell.Chest` (map character `C`), `FloorOptions.Chest` (click to toggle), `EditorTile.Chest`, a tooltip, a brown chest icon, and in the 3D view a brown slab with a gold clasp (`view.chestColor`, `view.chestTrimColor`).
- Art: Magic Seal is a horizontal zig-zag line (`sealLineColor`), Pit a row of spikes and Chute a slide (both `pitSymbolColor`). The old `pitSymbol`, `chuteSymbol` and `sealSpiralColor` settings and the spiral code were removed.

## Assumptions

- The chest has no contents and does nothing yet.
- Icons track the grid's cell size, so they are 32px at 1440x920.
- Where the box and icon sizes differ by an odd number the box is up to half a pixel off centre.

## Verification

`dotnet build` (0 warnings) and `dotnet test` (all pass), with layout tests for icon size, box size, 3px gap and panel fit, and a tile test for the chest.
