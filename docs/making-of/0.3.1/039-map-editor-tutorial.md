<!-- 261211_code -->
<!-- 261211_documentation -->

# 039 · A first-launch offer and a wizard tutorial for the map editor

- **Date:** 2026-12-11
- **Status:** In progress, awaiting a look on screen
- **Area:** tooling, map editor, onboarding

## The goal

The map editor now has a palette, six tools, undo, an inspector and floor tabs (chapters 035 to 038), and a new user has no way to learn it. The owner asked that the first time the editor is launched it asks whether they would like a tutorial, and that the tutorial be a detailed wizard that covers every topic, with images or animations where they help.

## What we did

- **The offer.** The first time the editor opens, a small question box asks "Would you like a short tutorial?" with SHOW ME and NO THANKS. That it was asked is kept as `MapEditorTutorialOffered` in the player's `preferences.json`, in the application-data folder, beside the phase-strip choices (`PlayerPreferences.LoadAll` reads the file whole so the editor cannot cost the board its settings). It is saved the moment the question is shown, so it is asked once whatever the answer.
- **The wizard.** 24 pages, each with a heading, a few paragraphs, an optional tip, a looping animation and, for pages about a part of the screen, a pulsing orange light on that part with the rest dimmed: the grid, the mini-map, the floor bar, the floor tabs, the palette tabs, the tiles, the tools, undo and redo, the inspector, SAVE and HELP. Back, Next and Skip, or the arrow keys, Enter and Esc. The topics are the grid and zoom, the mini-map, floors, floor tabs, the four palette tabs, picking a tile, SELECT, PAINT, ERASE, RECT, FILL, PICK, floors and ceilings, walls and doors, rooms in one drag, undo and redo, the inspector, adding objects, warps and keys, entrance, exit and stairs, the older OBJECTS tab, saving and leaving, and a closing page with the keys.
- **Animations.** Each page's animation is a script of timed steps in `Tutorial.json` (`move`, `click`, `fill`, `edge`, `mark`, `ghost`, `select`, `link`, `label`, `tool`, `clear` and their undoing twins), played on a small graph-paper grid with a pointer that eases between places and a ring where it clicks. `TutorialDemoState.At` works out what is shown at any moment of the loop from the script alone, so the animations are tested without a screen.
- **HELP button.** The bottom left of the editor has a HELP button that opens the wizard on its first page at any time.
- **Data first.** Every word, colour, page and animation is in `src/AppData/DungeonCrawler/MapEditor/Tutorial.json`, read into `TutorialSettings` (`src/Data/TutorialSettings.cs`), which names the file and page when a step, spotlight or anchor is unknown or out of order. The code is `src/Scenes/MapEditorTutorial.cs` and `TutorialDemoState.cs`.

## Decisions and trade-offs

- **Decision:** the "offered" flag lives in `preferences.json`, not in `AppData/`, because a published game only reads `AppData/` (it is unpacked once and never written again), while preferences are the player's own and already live in the application-data folder.
- **Decision:** animations are drawn from scripts, not recorded, so they use the editor's own look, stay sharp at any size and a new page needs no art. The pictures in this chapter are rendered from the same scripts.
- **Decision:** the wizard is a modal layer over the real editor and changes nothing in it, so a half-read tutorial can never damage a floor; the spotlights use the editor's real layout, so they follow it if it is rearranged.
- **Left alone:** the pages describe the objects the registry lists today. A new object type works in the editor with no code, but its page text would be added by hand.

## Pictures and attachments

![The question asked the first time the editor opens](assets/039-map-editor-tutorial/offer.png)

![The first page: a room built in three steps](assets/039-map-editor-tutorial/welcome.gif)

![RECT dragging out a block](assets/039-map-editor-tutorial/rect.gif)

![Walls painted on the side nearest the pointer, and a door](assets/039-map-editor-tutorial/walls.gif)

![A warp linked to its far end, and a key to its door](assets/039-map-editor-tutorial/warps.gif)

![The walls page, with the tiles lit and the rest dimmed](assets/039-map-editor-tutorial/spotlight-tiles.png)

## Verification

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors. `dotnet test src/Dungine.slnx`: all 423 tests pass, including new ones for the shipped file validating, unknown steps and out-of-order moments being refused, the pointer's easing, the loop wrapping, the wizard turning and closing, and the offered flag being kept beside the phase-strip choices.
- Every page was drawn to a picture from a copy of AppData (with its own preferences folder, so the real one was untouched) and read: the question, all 24 pages with their spotlights, and frame sequences of four animations.
- Not tried: the keys (the picture harness cannot press them), and a click-through of the real window by the owner.

## What's next

Nothing is planned. The owner's notes from using the tutorial decide what is changed, added or shortened.
