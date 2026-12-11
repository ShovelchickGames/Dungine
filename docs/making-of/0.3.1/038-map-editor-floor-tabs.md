<!-- 261211_code -->
<!-- 261211_documentation -->

# 038 · Floor tabs for the map editor

- **Date:** 2026-12-11
- **Status:** In progress, awaiting a look on screen (step 4 of 4)
- **Area:** tooling, map editor

## The goal

Switching floors took two clicks through a drop-down. Step 4 puts a numbered tab for each floor in a strip under the floor bar, so a floor is one click away.

## What we did

- **Tab strip.** One numbered tab per floor, the one on the grid lit, and "*" after a floor with unsaved changes. When the floors do not all fit the column, the strip shows those round the floor on the grid, with "<" and ">" at its ends for the floor before and after it. The drop-down box stays for jumping far in a long list.
- **Layout.** `MapEditorLayout.FloorTabs` (in `MapEditorScene.cs`) does the arithmetic; the options area starts one row lower to make room.
- **Switching** keeps the unsaved edits of the floor left, as the drop-down always has.

## Decisions and trade-offs

- **Decision:** the strip sits in the left column rather than over the grid, so the grid keeps its size.
- **Decision:** the drop-down stays rather than being replaced, since a floor file may be numbered up to the limit and a strip cannot show a hundred tabs.
- **Left alone:** the older OBJECTS-tab options and door and entrance panels still work beside the inspector; retiring them is a separate, larger change.

## Pictures and attachments

![Floor 2 on the grid, with the tab strip under the floor bar](assets/038-floor-tabs/floor-tabs.png)

## Verification

- `dotnet build src/Dungine.slnx`: 0 errors. `dotnet test src/Dungine.slnx`: all 416 tests pass, with a new one for the tab layout (all shown while they fit, the window following the loaded floor, step buttons clear of the tabs).
- Drawn to pictures from a copy of AppData: two tabs, then a click on tab 2 loading Floor 2.
- Not tried: a floor count that makes the strip scroll, on screen; and a click-through by the owner.

## What's next

Nothing further is planned for the editor's four steps; the owner's notes from using it decide what comes next.
