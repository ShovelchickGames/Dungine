<!-- 261210_code -->
<!-- 261211_documentation -->

# Dungine: Changelog

Newest first. Each entry points to the making-of chapters that tell the story; the full list is in the [making-of index](making-of/README.md).

## Version 0.3.3.0 (opened 2026-12-11)

> The making-of for this version is in [docs/making-of/0.3.3](making-of/0.3.3/README.md); the release notes are in the [0.3.3 release notes](rn/rn0.3.3.md).

### Changed

- The version is 0.3.3.0; the title screen reads "Dungine v0.3.3" and the title bar "Dungine 0.3.3" ([chapter 001](making-of/0.3.3/001-opening-0-3-3.md)).

## Version 0.3.2.0 (opened and closed 2026-12-11)

> The making-of for this version is in [docs/making-of/0.3.2](making-of/0.3.2/README.md); the release notes are in the [0.3.2 release notes](rn/rn0.3.2.md). The build had no warnings and all 466 tests passed on 2026-12-11. Most of the new look and motion was checked in pictures, not in the running game; see [Known issues](KNOWN-ISSUES.md).

### Added

- Layered torch flames that sway out of step, with a glowing rim, and torches that flicker on their own timing; the wall light flickers with them ([chapters 003](making-of/0.3.2/003-torch-flame.md), [008](making-of/0.3.2/008-torch-flicker.md) and [021](making-of/0.3.2/021-torch-light-and-rates-tuned.md)).
- Oak and steel doors in six versions each (single, mirrored, double, and each with a keyhole), with matching wooden and steel frames ([chapters 004](making-of/0.3.2/004-wider-doors.md) to [007](making-of/0.3.2/007-door-letters.md)).
- Doors swing open before the party steps through, inward or outward as the map editor's "Opens inward" and "Opens outward" options say ([chapter 010](making-of/0.3.2/010-swinging-doors.md)). A door that has swung open stays open for the rest of the visit to the floor ([chapter 013](making-of/0.3.2/013-doors-stay-open.md)).
- Map and Messages buttons in the dungeon's left column toggle transparent overlays in the view's upper corners ([chapter 009](making-of/0.3.2/009-map-and-message-overlays.md)).
- An Options button at the bottom of the dungeon's left column opens a window with a graphics slider: Classic, Classic + and Modern. The choice is remembered ([chapters 012](making-of/0.3.2/012-options-window.md) and [014](making-of/0.3.2/014-graphics-style-slider.md)).
- Smooth movement: steps and turns glide between squares and swing between facings in Classic + and Modern ([chapter 011](making-of/0.3.2/011-smooth-movement.md)).
- `NonameWorld.cart/`, the game's own data folder, laid over `Engine.pak/` at build time ([chapters 018](making-of/0.3.2/018-engine-pak-folder.md) to [020](making-of/0.3.2/020-game-data-moves-to-the-cart.md)).

### Changed

- The torchlight is warmer, amber-orange firelight, and the Classic stop runs at 1 frame a second (Classic + at 12; Modern at 60) ([chapter 021](making-of/0.3.2/021-torch-light-and-rates-tuned.md)).
- The Shovelchick Games wording in the startup intro is a darker, burnt orange ([chapter 016](making-of/0.3.2/016-darker-intro-orange.md)).
- The voices are in one file per speaker: `Dudeburg-Voice.json`, `CharacterVoice.json` and `MobVoice.json`, where `Voices.json` was ([chapter 017](making-of/0.3.2/017-voices-split-by-speaker.md)).
- `src/AppData` is `Engine.pak/`, at the top of the repository. Pronunciations are layered from the engine's common words and the cart's own; the flow after the intros and the floor settings are in the cart ([chapters 018](making-of/0.3.2/018-engine-pak-folder.md) to [020](making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
- Preferences are kept in a folder named `Dungine`. Preferences saved by earlier builds are not read; copy `preferences.json` across ([chapter 020](making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
- A code review of every folder of `src/` and the tests, with no change to what the player sees or hears: `Settings.cs` splits into nine files by area, `MapEditorScene.cs` into seven parts and `MapEditorLayout.cs`, `BabbleVoicePlayer` becomes `VoiceLinePlayer`, repeated code is written once, eight dead settings and other unused code go, and stale paths in the code's documentation are corrected. The tests go from 451 to 466 ([chapters 022](making-of/0.3.2/022-code-review-audio.md) to [030](making-of/0.3.2/030-code-review-tests.md)).
- `GenerateDocumentationFile` is on for every project, so with warnings treated as errors the build stops on missing or wrong XML documentation ([chapter 031](making-of/0.3.2/031-documentation-checked-on-every-build.md)).
- The version is 0.3.2.0; the title screen reads "Dungine v0.3.2" and the title bar "Dungine 0.3.2" ([chapter 001](making-of/0.3.2/001-opening-0-3-2.md)).

### Removed

- The arched door is no longer drawn or offered; floors that name it show the oak door ([chapter 002](making-of/0.3.2/002-retiring-the-arched-door.md)).
- The retired Dungine splash scene is deleted ([chapter 019](making-of/0.3.2/019-paths-follow-the-new-layout.md)).

### Fixed

- The two leaves of an open double door in a side wall are drawn far one first, so the near one is no longer covered by the far one ([chapter 015](making-of/0.3.2/015-open-door-leaf-order.md)).
- A turn that changes the picture at its very last column no longer crashes the game ([chapter 011](making-of/0.3.2/011-smooth-movement.md)).

## Version 0.3.1.0 (opened 2026-12-08, closed 2026-12-11)

> The making-of for this version is in [docs/making-of/0.3.1](making-of/0.3.1/README.md); the release notes are in the [0.3.1 release notes](rn/rn0.3.1.md). The build had no warnings and all 423 tests passed on 2026-12-11. Most of the new screens and animations have been checked only in pictures; see [Known issues](KNOWN-ISSUES.md).

### Added

- New Game plays a narrated story of Dudeburg in two scrolling parts, with watercolours, a skip control, and a voice made by the game; the town opens after it ([0.3.1 chapter 002](making-of/0.3.1/002-dudeburg-intro.md), refined in chapters [003](making-of/0.3.1/003-dudeburg-narrator.md) to [017](making-of/0.3.1/017-plainer-narrator-slight-vignette.md)).
- Zombie hands rise from the dirt before a combat square's card game, in real time, with generated hand shapes and shaded figures ([chapters 023](making-of/0.3.1/023-zombies-emerge.md) to [030](making-of/0.3.1/030-hands-claw-through-the-dirt.md)).
- A skeleton climbs out of the dirt before a fight with Skeletons or Skeleton Warriors, and grips the ground hand over hand ([chapters 031](making-of/0.3.1/031-skeleton-climbs-out.md) to [033](making-of/0.3.1/033-skeleton-climbs-hand-over-hand.md)).
- A new blank floor is filled with dirt in random styles, and its ceiling is one of four rock textures ([chapters 021](making-of/0.3.1/021-new-floors-are-dirt.md) and [024](making-of/0.3.1/024-smooth-rock-ceilings.md)).
- A registry of tiles and objects in `DungeonCrawler/Registry`, so a new wall, floor, ceiling or item is a line of data ([chapter 022](making-of/0.3.1/022-floors-in-a-format-that-can-grow.md)).
- Map editor: a palette of floor, ceiling, walls and object tabs; the tools SELECT, PAINT, ERASE, RECT, FILL and PICK (keys S, P, E, R, F and I); undo and redo ([chapters 035](making-of/0.3.1/035-map-editor-palette-and-paint.md) and [036](making-of/0.3.1/036-map-editor-walls-tools-undo.md)).
- Map editor: an inspector on the right that lists a square's objects and edits them from the registry, with warps showing their far end ([chapter 037](making-of/0.3.1/037-map-editor-inspector.md)).
- Map editor: a numbered tab for each floor under the floor bar ([chapter 038](making-of/0.3.1/038-map-editor-floor-tabs.md)).
- Map editor: the first time it opens, it asks whether to show a 24-page tutorial; a HELP button brings the tutorial back ([chapter 039](making-of/0.3.1/039-map-editor-tutorial.md)).

### Changed

- The Shovelchick Games and "Powered by Dungine" intro images sit on white. The name "Shovelchick Software" becomes "Shovelchick Games" in orange, in the game's UI font ([chapter 034](making-of/0.3.1/034-white-intros-software-to-games.md)).
- The dungeon screen shows only the view, which fills the window's height and sits on the right edge. The party portraits, the facing compass and the message log are removed, and the debug map is hidden by default ([chapters 018](making-of/0.3.1/018-simpler-dungeon-crawler-screen.md) to [020](making-of/0.3.1/020-dungeon-view-on-the-right.md)).
- Dungeon floor files are version 2: each cell can have its own floor and ceiling, each edge its own wall or door, and a cell holds any number of objects such as torches, signs and combats. Floors in the first format are converted when read, and `Floor01.json` was converted ([chapter 022](making-of/0.3.1/022-floors-in-a-format-that-can-grow.md)).
- The version is 0.3.1.0; the title screen reads "Dungine v0.3.1" and the title bar "Dungine 0.3.1" ([chapter 001](making-of/0.3.1/001-opening-0-3-1.md)).

## Version 0.3.0.0 (closed 2026-12-08)

> Started 2026-12-07 in the `Dungine-0.2.3` repository from a copy of *TheVampireAndHisDog*; it was numbered 0.2.3.0 at first and became 0.3.0.0 the same day, in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. The build had no warnings and all 366 tests passed on 2026-12-08. Much of it has not been checked by hand; see [Known issues](KNOWN-ISSUES.md) and the [0.3.0 release notes](rn/rn0.3.0.md).

### Added

- The exit sign throws small red reflections on its square's walls and ceiling that follow the swing ([0.3.0 chapter 037](making-of/0.3.0/037-localized-exit-reflections.md)), later made larger and brighter ([0.3.0 chapter 038](making-of/0.3.0/038-larger-exit-reflections.md)).
- Four matching stone wall textures, chosen at random for each wall and saved with the floor ([0.3.0 chapter 033](making-of/0.3.0/033-stone-wall-variants.md)).
- OUT squares have a red EXIT sign that hangs from the ceiling, swings and lights its surroundings ([0.3.0 chapter 031](making-of/0.3.0/031-swinging-exit-sign.md)).
- Two more styles for the visible two-way door: rectangular oak and steel plate ([0.3.0 chapter 029](making-of/0.3.0/029-dungeon-door-styles.md)).
- A mode announcer, made by code, speaks when debug or design mode is switched on, in a deep arena style (chapters [016](making-of/0.3.0/016-mode-announcer-voices.md) to [018](making-of/0.3.0/018-arena-announcer-style.md)).
- Debug and design modes are switched on by clicking spots on the startup screens and last until the game exits; the marker files are gone. A key's tooltip names the door it opens ([0.3.0 chapter 015](making-of/0.3.0/015-intro-hotspots-and-session-modes.md)).
- A key opens one door: the editor links them, a silver key lies on the floor, and the door stays locked without it ([0.3.0 chapter 013](making-of/0.3.0/013-map-editor-key-door-link.md)).
- Teleporters are placed as pairs, work both ways and move the party ([0.3.0 chapter 006](making-of/0.3.0/006-map-editor-paired-teleporters.md)).
- Map editor: tooltips, clickable icons, grid numbers, a floor dropdown, a Chest and new Seal, Pit and Chute art (chapters [003](making-of/0.3.0/003-map-editor-buttons-move-left.md) to [014](making-of/0.3.0/014-map-editor-icon-size-and-chest.md)).
- Stepping onto a combat square in the dungeon opens the card game against its mob, then returns to the dungeon ([0.3.0 chapter 036](making-of/0.3.0/036-combat-squares-play-a-card-game.md)).
- The entrance can allow leaving, and can have the hanging exit sign, lit and swinging as set ([0.3.0 chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).
- A COMPONENTS heading in the map editor's right column, and a light that circles what is selected ([0.3.0 chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).
- Dragging with the right button moves the zoomed map editor grid; darkness can be painted by dragging; Delete clears the selected square after asking ([0.3.0 chapter 030](making-of/0.3.0/030-drag-paint-clear-and-quit.md)).
- The map editor's options are always shown, and one can be picked first and then put on squares ([0.3.0 chapter 028](making-of/0.3.0/028-pick-then-place.md)).
- The visible two-way door's sides and style show right of the grid ([0.3.0 chapter 028](making-of/0.3.0/028-pick-then-place.md)).
- The map editor's "+" asks whether to insert above or below, and the new floor's size ([0.3.0 chapter 028](making-of/0.3.0/028-pick-then-place.md)).
- A mini-map in the map editor shows the whole floor and outlines the part the zoomed grid shows ([0.3.0 chapter 026](making-of/0.3.0/026-mini-map-and-small-controls.md)).
- The mouse wheel zooms the map editor's grid, down to 8×8 ([0.3.0 chapter 020](making-of/0.3.0/020-map-editor-zoom.md)).
- Entrance (IN) and Exit (OUT) squares: the entrance is where the party starts, and stepping onto an exit returns to the town ([0.3.0 chapter 021](making-of/0.3.0/021-entrance-and-exit.md)).
- The map editor keeps unsaved edits on several floors, and SAVE asks, then writes them all ([0.3.0 chapter 022](making-of/0.3.0/022-save-every-changed-floor.md)).
- The map editor's floor list scrolls when the floors do not all fit (more than 24): the mouse wheel over the list, or its scroll bar. The floor on the grid stays in view when floors are inserted or removed ([chapter 037](making-of/0.2.3/037-a-scrolling-floor-list.md)).
- A blank 32×32 floor 1 is made and saved when the dungeon starts without one; its name and size are `blankFloor` in `DungeonCrawlerUI.json` ([chapter 032](making-of/0.2.3/032-a-blank-first-floor.md)).

### Changed

- The exit sign's glow is mostly on the sign itself, slight on its square's walls and ceiling, and gone from the floor ([0.3.0 chapter 035](making-of/0.3.0/035-a-softer-exit-glow.md)).
- A quick tap of the left button is no longer missed, and the words beside an entrance box tick it ([0.3.0 chapter 034](making-of/0.3.0/034-quick-taps-and-the-entrance-boxes.md)).
- The visible two-way door has a 48-pixel icon, and its sides are picked only on the right, laid out as a compass; tooltips are smaller and not bold ([0.3.0 chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).
- The exit sign lights only its own square, and its lettering turns about it ([0.3.0 chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).
- On a Mac, Quit Dungine and Cmd+Q exit without asking; the window's Close button still asks ([0.3.0 chapter 030](making-of/0.3.0/030-drag-paint-clear-and-quit.md)).
- The map editor's door style pictures are bigger and fill the right column ([0.3.0 chapter 030](making-of/0.3.0/030-drag-paint-clear-and-quit.md)).
- Black lines part the map editor's grid from its columns ([0.3.0 chapter 028](making-of/0.3.0/028-pick-then-place.md)).
- The ponytail on the first startup screen goes on to "Powered by Dungine" instead of skipping to the title ([0.3.0 chapter 028](making-of/0.3.0/028-pick-then-place.md)).
- The map editor says FLOOR instead of LEVEL, and floors are named "Floor #". "+" and "-" are bigger and bold, the floor box has no arrow, the mini-map is narrower, and a selected cell's options are in the left column ([0.3.0 chapter 027](making-of/0.3.0/027-floors-and-a-single-column.md)).
- Floors run from 1 to 99 (`maxFloorNumber` in `Dungeon.json`) ([0.3.0 chapter 027](making-of/0.3.0/027-floors-and-a-single-column.md)).
- The map editor's floor controls are smaller, in a regular-weight font, black with white text; SAVE sits in the same row, grey until there is something to save and then light green; CLOSE matches it ([0.3.0 chapter 026](making-of/0.3.0/026-mini-map-and-small-controls.md)).
- The solution file is `src/Dungine.slnx`, no longer at the repository root, so build and test commands run from the root name it ([0.3.0 chapter 025](making-of/0.3.0/025-the-solution-moves-into-src.md)).
- The project is named Dungine in code and files too: `Dungine.slnx`, `src/Dungine.csproj`, the `Dungine` namespace and executable, and `tests/Dungine.Tests/`. Preferences stay in the `TheVampireAndHisDog` folder ([0.3.0 chapter 002](making-of/0.3.0/002-the-code-is-named-dungine.md)).
- Doors in the dungeon are doorways: an arch of dressed stone in the wall round a plank door with iron strap hinges and a ring, tinted and lit like the walls (`doorColor`, `doorIronColor` and `doorFrameColor`; [chapter 039](making-of/0.2.3/039-real-doors.md)).
- A torch on a side wall is turned toward the party, and stands at the further end when the wall also has a sign (chapter 039).
- A sign's plank gaps, crack and scratches keep clear of its words (chapter 039).
- The map editor saves floors to `src/AppData/DungeonCrawler/DungeonMap/`, and the dungeon plays them from there, whenever the game runs from a build or publish inside the source tree; otherwise it uses its own `AppData/` and says so ([chapter 040](making-of/0.2.3/040-floors-in-the-source.md)).
- The title screen's menu buttons are in the standard UI font ([chapter 036](making-of/0.2.3/036-standard-font-buttons.md)).
- The "+" and "-" of the editor's floor list are narrower, so the floor names can be read ([chapter 037](making-of/0.2.3/037-a-scrolling-floor-list.md)).
- A floor can be at most 32×32 (`maxFloorSize` in `DungeonCrawler/Dungeon.json`), and the map editor's grid and the floors its "+" button inserts are that size (chapters [035](making-of/0.2.3/035-floors-up-to-24.md) and [0.3.0 019](making-of/0.3.0/019-floors-up-to-32.md)).
- The map editor opens in a 1440×920 window (`windowWidth` and `windowHeight` in its settings) that cannot be resized; closing it puts the window back as it was (chapters [033](making-of/0.2.3/033-the-editors-window.md) and [034](making-of/0.2.3/034-a-fixed-editor-window.md)).
- Walls, doors and rock block torchlight; Darkness cells, and signs and signposts in them, show only what torches light; the floor and ceiling are drawn cell by cell ([chapter 028](making-of/0.2.3/028-aragorn-starts.md)).
- The agent instruction files are in `.github/agents/`, and `AGENT.md` is deleted ([0.3.0 chapter 023](making-of/0.3.0/023-agent-files-move.md)).
- The version is 0.3.0.0 ([0.3.0 chapter 001](making-of/0.3.0/001-version-0-3-0.md)).
- The title screen shows "Dungine v0.3.0" as one centred line of text in the standard UI font, in place of the title images, and the window's title bar reads "Dungine 0.3.0" (chapters [029](making-of/0.2.3/029-title-screen.md) and [031](making-of/0.2.3/031-plain-title.md)).

### Fixed

- A sign and a torch on the same wall no longer overlap: the sign moves aside, shrinking if it must ([chapter 038](making-of/0.2.3/038-the-on-screen-pass.md)).
- The editor shows a floor's outside walls: they were black against the black window, and the grid now has an off-white border (chapter 038).
- The LIGHT SOURCE tick boxes have their own line, so their N, E, S and W can be read (chapter 038).

### Removed

- The ten floors carried over from the first iteration.
- The lore documents in `docs/lore/`; the folder stays, empty ([0.3.0 chapter 024](making-of/0.3.0/024-the-lore-is-removed.md)).
- Elevators: the elevator cells on floors 1 to 9 are ordinary floor, and the `E` cell kind is gone from the floor format and the map editor ([chapter 030](making-of/0.2.3/030-no-more-elevators.md)).

## Version 0.2.3.0 (first iteration, closed 2026-12-07)

> Started 2026-12-06 as version 0.1.0.0 from *TheLight* 0.1.0.0; the version became 0.2.3.0 on 2026-12-07. See the [release notes](rn/rn0.2.md). The build had no warnings and 296 tests passed on 2026-12-07; none of the new screens has been confirmed on screen by the assistant who built them, and [Known issues](KNOWN-ISSUES.md) lists what is unchecked.

### Added

- **Started from *TheLight* 0.1.0.0** (engine, card sets, keywords, Magic-style combat, Shards, the Shovelchick Games → Powered by Dungine intro, the title screen buttons, the exit and forfeit questions, and the babble and formant voice engines with `Voices.json`), renamed The Vampire and his Dog, with "THE / VAMPIRE / AND HIS DOG" on the title screen (chapter 001).
- **Intro and dungeon intro placeholders.** New Game shows an INTRO PLACEHOLDER screen before the town; the town's well shows a DUNGEON INTRO PLACEHOLDER screen; each has a [CONTINUE] button (chapter 004).
- **The dungeon crawler**, the first of the game's styles: a first-person view of a grid dungeon drawn in perspective, with the party's portraits (Count Vorhees and Jeffery), a compass, a message log, and movement by keys and gamepad (chapter 005). The walls are textured stone that follows the perspective (chapters 006, 010 and 011), and walls, doors and one-way doors are drawn on the edges between cells.
- **Dungeon floors.** A floor file format with walls, doors, one-way doors, warps and marks (chapter 007) and all ten floors of the dungeon design, "The Undercroft" (chapters 009, 010 and 021). The party walks them cell by cell; stepping onto a down or up stair loads the floor below or above and puts the party on the matching stair, and the up stair of Floor 1 leads back to the town (chapter 022). Floors 6 and 9 have no up stair, so the party arrives at the floor's start.
- **A debug map.** With `debug.mode` on, a top-down map of the level shows the party's cell and the way it faces (chapter 008).
- **Design Mode and the Dungeon Crawler Map Editor.** An empty `design.mode` file in the runtime `AppData/` folder turns on Design Mode (chapter 012). In it, a click in the upper-left corner of the dungeon view (40 design pixels, `editorCorner`) opens the editor, and its CLOSE button returns to the dungeon on the same floor and square, asking first about unsaved edits (chapter 024). The editor:
  - shows a 32×32 grid as tall as the window, with each floor centred on it, the floors of `AppData/DungeonCrawler/DungeonMap/` in a two-column "LEVEL #" list with "+" (insert a blank 20×20 floor below) and "-" (remove), each asking first, SAVE above a legend of the map's colours and icons, and a cell's details to the right of the grid on hover (chapters 013 to 015, 019 and 020);
  - lets a click on a cell set its options: four kinds of door (visible or hidden, two-way or one-way) on each side, stairs, light source, darkness, magic seal, inaccessible, pit, chute, rotator, message, comment, key, combat (with a drop-down of RANDOM and every mob) and special event, and teleporter start and end (chapters 016 and 023);
  - draws the grid as specified: off-white, black walls with 2-pixel outer walls, doors with arrows, a tile and symbol for each kind of cell (chapters 017 and 019), a 2-pixel dark green line from a selected teleporter to the other end, and a wall sign or signpost for a message (chapter 021);
  - saves floors to the runtime `AppData/` folder only; edited floors must be copied back to `src/AppData/DungeonCrawler/DungeonMap/` to keep them.
- **Messages in the dungeon.** A cell's message shows as a sign on its first wall (north, east, south, west) or a signpost in a cell with no wall, and goes to the log when the party steps in (chapter 022). The board is painted as old wood (grain, knots, plank gaps, scratches, a crack, weathering, bolts) with the message written on it, sized to fit up to five lines of fourteen letters (chapter `023-worn-wood-signs`).
- **Light sources and torches.** The editor's ELEVATOR option became LIGHT SOURCE with N, E, S and W tick boxes, any number together, saved as `torches` (such as `"NE"`) in a cell's `notes`. The editor draws a small torch on each ticked side; the crawler hangs a painted torch (iron plate, wooden handle with bands, pitch-wrapped head, flame and glow) on each of those walls (chapter 025).
- **Flickering torches and torchlight.** Each torch's flame changes height and lean about 15 times a second, each on its own time; torches add a warm glow to their wall and a warm brightening, fading to nothing three cells away, to nearby walls, doors, floor and ceiling (chapter 026).

### Changed

- **Title screen buttons** are NEW GAME (which was Play), LOAD GAME (new, a placeholder that does nothing yet), SETTINGS and QUIT. Deckbuilder is off the menu (chapter 002).
- **Count Vorhees is the player** instead of Lady Light. He is purple and white and plays a 40-card Purple and White deck from Unlimited (chapter 003).
- **AppData folders reorganised.** Characters are under `Actor/` (`Boss/`, `Everwoven/`, `Mob/`); the dungeon crawler is under `DungeonCrawler/` (`UI/DungeonCrawlerUI.json`, `MapEditor/DungeonCrawlerMapEditor.json`, `DungeonMap/Floor<NN>.json`, `Asset/StoneWall.png` and `Town/`). `Card/Library.json` lists `Actor/Mob` (chapter 018).
- **The town's well always starts the dungeon**, in Design Mode too (before, Design Mode sent it straight to the editor; chapter 024).
- **The dungeon's six movement buttons are gone**; the party moves by keys and gamepad (chapter 008).
- **Going from the dungeon to the town** now switches the window's shape (chapter 022).
- **Version** 0.2.3.0, in `src/TheVampireAndHisDog.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`.

### Removed

- **The Collection screen** and its button, data and tests (chapter 002).
- **The simple dungeon map type** and the Undercroft map file, which the floors replaced (chapter 009).
- **The elevator option in the map editor.** Elevator cells (`E`) are still in the floor files and still load and draw in the editor, but the editor no longer offers them (chapter 025).

---
