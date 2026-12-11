<!-- 261211_code -->
<!-- 261211_documentation -->

# 035 · A palette and painting for the map editor

- **Date:** 2026-12-11
- **Status:** In progress, awaiting a look on screen (step 1 of 4)
- **Area:** tooling, map editor

## The goal

The owner asked for a map editor that is easy to use, can make fairly complex dungeons and has room to grow as new tiles and items arrive. The plan, agreed in the thread, is a palette on the left that fills itself from the registry, the grid in the middle, an inspector on the right and floor tabs on top, built in four steps. This is step 1: tabs, tools and a palette driven by `Tiles.json`, with painting on the floor and ceiling layers.

## What we did

- **Palette.** `src/Scenes/MapEditorPalette.cs` is new. Under the floor bar are three tabs, FLOOR, CEILING and OBJECTS. The first two list every tile the registry gives that layer, as a picture (the tile's texture, or, for tiles such as stairs and pits, the same swatch the grid already uses), so a tile added to `Tiles.json` appears with no code change. OBJECTS is the editor's old option palette, moved down under the tabs and otherwise unchanged until step 3.
- **Tools.** SELECT (a click selects a square, as before), PAINT (click or drag puts the picked tile on each square crossed, the line between two updates filled in) and ERASE (puts the layer's plain tile back: dirt for the floor, no ceiling for the ceiling). Picking a tile switches to PAINT; picking it again puts it down. Esc goes back to SELECT.
- **Model.** `FloorEditor` gained `CeilingTileAt`, `SetFloorTile`, `EraseFloorTile`, `SetCeilingTile` and `EraseCeilingTile`. Painting rock walls the cell in as the old inaccessible option does, rock or an exit is refused on the entrance, and a floor with no ceiling grid gets one the first time a ceiling is painted.
- **Layer view.** On the FLOOR tab, open floor shows its texture under its marks; on the CEILING tab the ceiling textures lie over the grid. The mini-map still shows the plain plan.
- **Settings.** The tab, tool and hint words, the tile size and the gap are in a new `palette` block of `DungeonCrawlerMapEditor.json`.

## Decisions and trade-offs

- **Decision:** the new palette sits beside the old option palette as a tab, instead of replacing it, so nothing the editor could do is lost before the inspector (step 3) takes over objects.
- **Decision:** a tile's name is its id without the layer, in words ("Stairs Down"), instead of a new name field in the registry, so the registry format stays as it is.
- **Not done:** walls and doors are not on a tab yet (step 2), and there is no undo, rectangle or fill yet.

## Pictures and attachments

![The floor tab with rock painted](assets/035-palette-and-paint/floor-tab.png)

![The ceiling tab](assets/035-palette-and-paint/ceiling-tab.png)

## Verification

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors. `dotnet test src/Dungine.slnx`: all 403 tests pass, including new ones for painting, erasing, the ceiling grid and the tile names.
- The editor was drawn to pictures from a copy of AppData (so the real floors were untouched): the tabs, picking a tile, a painted drag, the ceiling view and the objects tab.
- Not yet looked at on screen by the owner.

## What's next

Step 2: wall and door painting on a fourth tab, Rectangle, Fill and Eyedropper tools, and Undo and Redo.
