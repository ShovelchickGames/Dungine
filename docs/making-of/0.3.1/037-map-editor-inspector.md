<!-- 261211_code -->
<!-- 261211_documentation -->

# 037 · An inspector for the map editor's objects

- **Date:** 2026-12-11
- **Status:** In progress, awaiting a look on screen (step 3 of 4)
- **Area:** tooling, map editor

## The goal

Objects (signs, combats, warps, keys and the rest) were set with a fixed list of options. Step 3 gives the right column an inspector that shows whatever is on the selected square and builds each object's form from the registry, so a new object type in `Objects.json` needs no editor code.

## What we did

- **Inspector.** Selecting a square shows its floor, ceiling and four sides, then an OBJECTS list. Each object has a heading with an "x" to remove it and one row per property its registry entry lists: a tick box for a bool, a text field for a string or number, a drop-down-style button for an enum (and for a combat's mob), and a pick button for a cell or a side.
- **Adding.** "+ ADD OBJECT" lists the registry's types; a type that goes on a side asks which, and a type that holds one at most is not offered twice. A new object starts with a value for every required property. A warp or key that needs a cell or a side waits for a click on the grid (Esc cancels).
- **Warps.** The far end of a warp shows on its own square as "WARP FROM x, y"; it is changed from the square that owns it.
- **Checks.** Every change makes a new floor file, which is validated (`FloorObjectEdits.Problem`) and read back by `FloorEditor`; a change the editor would drop is refused with "NOT ALLOWED HERE". Undo and redo cover all of it.
- **New code.** `src/Rules/FloorObjectEdits.cs` (the changes, with no screen needed), `src/Scenes/MapEditorInspector.cs` (the rows), and an `inspector` block of words in `DungeonCrawlerMapEditor.json`.

## Decisions and trade-offs

- **Decision:** objects are edited as whole-file transforms, not by methods on the editor, so every present and future object kind works the same way and the history needs nothing extra.
- **Left for step 4:** the old OBJECTS-tab options and right-column door and entrance options still exist beside the inspector; they are retired with the polish.

## Pictures and attachments

![A message and a warp on one square, the warp's other end picked on the grid](assets/037-inspector/inspector-message-and-warp.png)

## Verification

- `dotnet build src/Dungine.slnx`: 0 errors. `dotnet test src/Dungine.slnx`: all 415 tests pass, including new ones for adding, finding, changing and removing objects, mirrored warps, unique types and blaming only new problems.
- Drawn to pictures from a copy of AppData: adding a combat, a message (typed text) and a warp (target picked), and the mirrored warp on its far end.
- Not tried: keys and hidden doors through the inspector, the keyboard shortcuts, and a click-through of the real window by the owner.

## What's next

Step 4: a floor tab strip along the top, mini-map placement and polish.
