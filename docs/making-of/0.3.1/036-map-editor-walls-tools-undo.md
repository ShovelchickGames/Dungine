<!-- 261211_code -->
<!-- 261211_documentation -->

# 036 · Walls, doors, bigger tools and undo for the map editor

- **Date:** 2026-12-11
- **Status:** In progress, awaiting a look on screen (step 2 of 4)
- **Area:** tooling, map editor

## The goal

Step 1 gave the editor a palette and painting for floors and ceilings. Step 2 adds what a complex dungeon needs most: walls and doors you can paint, tools that cover a lot of ground at once, and a way back from a mistake.

## What we did

- **WALLS tab.** Lists the registry's open edge, walls and doors (`edge.open`, `wall.*`, `door.*`). A click or drag paints the side of the square nearest the pointer, which is lit orange as you move; the neighbouring square sees the same edge. Walls with a picture show it as a strip along the edge. `FloorEditor.SetEdgeTile` refuses a door beside solid rock and an open edge at the rim or beside rock, and a door that is replaced loses its hidden mark, writing and keys.
- **Tools.** RECT drags out a block (floor and ceiling tiles fill it; on the walls tab the walls or doors go round its outline, a room in one drag, with an orange preview). FILL paints the joined squares of one tile (floor and ceiling). PICK takes up the tile of a square or side as the tile to paint with. ERASE on the walls tab puts back the plain edge: open between open squares, wall at the rim or beside rock.
- **Undo and redo.** UNDO and REDO buttons, and Cmd or Ctrl+Z, Shift+Cmd+Z and Cmd+Y. `FloorHistory` (`src/Rules/FloorHistory.cs`) keeps a snapshot per step for each floor; a drag, a rectangle or a word typed is one step. Undoing back to what is saved clears the "*". It covers the old option palette too, since it watches the whole floor. Saving, discarding, and inserting or removing a floor reset it.
- **Tool keys.** S select, P paint, E erase, R rect, F fill, I pick, while nothing is being typed.
- **Settings.** The new words (`tabs`, `tools`, `actions` and the hints) are in the `palette` block of `DungeonCrawlerMapEditor.json`.

## Decisions and trade-offs

- **Decision:** undo takes a snapshot of the whole floor (a floor is at most 32 by 32) rather than recording each edit, so every present and future kind of edit can be undone without writing an inverse for it.
- **Decision:** hidden doors, door writing and torches stay in the OBJECTS tab until the inspector (step 3).
- **Not done:** fill does not work on the walls tab; it says so.

## Pictures and attachments

![A room of stone walls dragged out with RECT, a door painted, and the side under the pointer lit](assets/036-walls-tools-undo/walls-room-and-door.png)

## Verification

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors. `dotnet test src/Dungine.slnx`: all 409 tests pass, including new ones for edge painting and its refusals, replacing a door, fill, a room outline and the history.
- Drawn to pictures from a copy of AppData: the walls tab, a room by RECT, a door, and an undo and redo by their buttons.
- Not tried: the keyboard shortcuts (the picture harness cannot press keys), and a click-through of the real window by the owner.

## What's next

Step 3: an inspector on the right that edits whatever is selected, including objects (torch, sign, combat, warp and the rest) from their registry properties.
