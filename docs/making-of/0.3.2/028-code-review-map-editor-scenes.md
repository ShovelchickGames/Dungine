<!-- 261211_code -->
<!-- 261211_documentation -->

# 028: Code review, part 7: the map editor's scenes

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, Dungeon Crawler Map Editor

## The goal

The last part of the scenes' review (after [chapter 027](027-code-review-town-and-intro-scenes.md)) covers the Dungeon Crawler Map Editor: `MapEditorScene`, its art, palette, inspector, view and tutorial, and the tutorial's animations. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **One file of 3,329 lines becomes eight.** `MapEditorScene.cs` held the whole editor and, after it, the layout arithmetic and the small types the editor uses. The scene is now a partial class in seven files, as `GameBoardScene` and `DungeonScene` already are, and the rest has a file of its own:
  - `MapEditorScene.cs`: the fields, the constructor, the areas of the screen, the update and `Dispose`.
  - `MapEditorScene.Inspector.cs`: the object inspector.
  - `MapEditorScene.Painting.cs`: the palette, the brushes and tools, painting, rectangles, and undo and redo.
  - `MapEditorScene.CellOptions.cs`: the keyboard shortcuts, clicks on the grid, the selected cell's options, the door and entrance options, the list of mobs and typing.
  - `MapEditorScene.Floors.cs`: scrolling, panning and zooming, the floor bar, tabs and list, the questions, and inserting, removing, loading and saving floors.
  - `MapEditorScene.Drawing.cs`: drawing the grid, its links and numbers, the widgets and the tooltips.
  - `MapEditorScene.Panels.cs`: drawing the list of mobs, the floor tabs and list, the controls, the options beside the grid and the boxes that ask.
  - `MapEditorLayout.cs`: `MapEditorLayout`, `MapEditorInfo` and the records the editor lays out and asks with.

  The members were moved, not changed: a script checked that the eight files hold exactly the lines of the old one, in the same order, plus each file's header. Each file keeps only the `using` lines it needs.
- **Two unused members are gone.** `MapEditorLayout.CompassKinds` and `MapEditorLayout.CompassBlocks` were used nowhere, in the code, the tests or the data.
- **Every member has its XML documentation.** About fifty members had a `//` comment, nothing, or a summary without its `<param>` and `<returns>` tags: the editor's drawing of symbols, signs and torches, the layout's helpers, the tutorial's drawing and the animation's steps. `MapEditorSettings` gains the two `<param>` tags the compiler's check found missing (`Palette` and `Inspector`), and the scene's summary names its settings file where it is now, under `Genre/`.

## Decisions and trade-offs

- **Decision:** the split follows what the player does in the editor, so a change to, say, saving touches one file of under 400 lines. `MapEditorLayout.cs` is the largest at about 650 lines, but it is all layout arithmetic that needs no graphics device, and the tests reach it directly.
- **Decision:** with this part, a build with the compiler's documentation check on finds nothing missing in `src/`.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 465 of 465 on 2026-12-11. A build of `src/Dungine.csproj` with `GenerateDocumentationFile` on gives no warnings. The game was not launched: the code was moved, not changed, and the two members removed were unused.

## What's next

The next slice, `src/Startup/` and the files at the root of `src/`.
