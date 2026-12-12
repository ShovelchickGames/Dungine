<!-- 261211_code -->
<!-- 261211_documentation -->

# The Making of Dungine 0.3.2

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](../../CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

Dungine 0.3.2 carries on from [0.3.1](../0.3.1/README.md). It opened and closed on 2026-12-11 ([chapter 001](001-opening-0-3-2.md)).

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-opening-0-3-2/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

Numbering starts at 001 for each version. The next free number is 032.

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-11 | [Opening 0.3.2](001-opening-0-3-2.md) | The version, title screen and title bar become 0.3.2. |
| 002 | 2026-12-11 | [Retiring the arched door](002-retiring-the-arched-door.md) | The coded arched door is no longer drawn or offered; floors that name it show the oak door. |
| 003 | 2026-12-11 | [A wispier torch flame](003-torch-flame.md) | The torch flame becomes tall, wispy and layered, with a glowing ember rim. |
| 004 | 2026-12-11 | [Wider oak and steel doors](004-wider-doors.md) | The oak and steel doors fill 92% of the wall instead of 76%. |
| 005 | 2026-12-11 | [Redrawn doors with matching frames](005-redrawn-doors.md) | The oak and steel door pictures are redrawn as wider double doors, unstretched, with a wooden and a steel frame. |
| 006 | 2026-12-11 | [Door pictures A and B](006-door-a-and-b.md) | The redrawn double doors are renamed `_B`, and single-door versions are added as `_A`. |
| 007 | 2026-12-11 | [Door pictures A to F](007-door-letters.md) | Six versions of each door: single, mirrored, double, and each with a keyhole. The game draws C. |
| 008 | 2026-12-11 | [Torches that flicker on their own](008-torch-flicker.md) | Each torch flickers and runs its flame on its own timing, and the light on nearby walls flickers with it. |
| 009 | 2026-12-11 | [Map and message overlays](009-map-and-message-overlays.md) | Map and Messages buttons in the left column toggle transparent overlays in the view's upper corners. |
| 010 | 2026-12-11 | [Swinging doors](010-swinging-doors.md) | A door swings open before the party steps through it, inward or outward as the map editor says. |
| 011 | 2026-12-11 | [Smooth movement](011-smooth-movement.md) | A `movement` setting in `DungeonCrawlerUI.json` chooses instant steps (the default) or a view that glides between squares and swings between facings. |
| 012 | 2026-12-11 | [Options window](012-options-window.md) | An Options button at the bottom of the left column opens a half-size window with a smooth movement tick box, remembered between runs, and a Close button. |
| 013 | 2026-12-11 | [Doors stay open](013-doors-stay-open.md) | A door that has swung open stays open, from both faces, until the floor is entered anew. |
| 014 | 2026-12-11 | [Graphics style slider](014-graphics-style-slider.md) | The Options tick box becomes a slider: Classic (instant moves, torches at 3 fps and in step), Classic + (15 fps) and Modern (60 fps). |
| 015 | 2026-12-11 | [Open door leaf order](015-open-door-leaf-order.md) | The two leaves of an open double door in a side wall are drawn far one first, so the near one is no longer covered. |
| 016 | 2026-12-11 | [Darker intro orange](016-darker-intro-orange.md) | The "Shovelchick Games" wording in the startup intro fades to a darker, almost brown orange (`#8C4A12`). |
| 017 | 2026-12-11 | [Voices split by speaker](017-voices-split-by-speaker.md) | `Voices.json` becomes `Dudeburg-Voice.json`, `EverwovenVoice.json` and `MobVoice.json`, read and joined at load. |
| 018 | 2026-12-11 | [AppData becomes Engine.pak](018-engine-pak-folder.md) | The genre data moves to a top-level `Engine.pak/`, and each game's own files to a `<GameName>.cart/`. |
| 019 | 2026-12-11 | [Paths follow the new layout](019-paths-follow-the-new-layout.md) | The code, data and tests read the new paths; a build-time copy lays the cart over the engine; the Dungine splash scene is deleted. |
| 020 | 2026-12-11 | [Game data moves to the cart](020-game-data-moves-to-the-cart.md) | Town sounds, game words, the Dudeburg intro settings, the flow after the intros and the game's title move to the cart; the preferences folder is `Dungine`. |
| 021 | 2026-12-11 | [Torch light and the graphics rates, tuned](021-torch-light-and-rates-tuned.md) | The torch light is warmer and the flames more detailed; Classic runs at 1 frame a second and Classic + at 12. |
| 022 | 2026-12-11 | [Code review, part 1: Audio](022-code-review-audio.md) | The review of the code begins with `src/Audio/`: a clearer player name, one sample count, no unused dictionary, corrected and completed XML docs, and a test of the joined voice files. |
| 023 | 2026-12-11 | [Code review, part 2: Data](023-code-review-data.md) | `Settings.cs` splits into nine files by area, data paths are named once, `GameData` repeats itself less, eight dead settings go, stale paths in the docs are corrected, and two tests are added. |
| 024 | 2026-12-11 | [Code review, part 3: Rules](024-code-review-rules.md) | `src/Rules/` names the side letters and the one-way doors once, drops two one-line aliases, stops allocating in the rarity sort, the flood fill and the JSON writer, documents every private member, and gains a test of the side letters. |
| 025 | 2026-12-11 | [Code review, part 4: the dungeon's scenes](025-code-review-dungeon-scenes.md) | Turning, stepping and the far face of a door are named once, the squares kept by floor share a helper, the torch painter and two button pictures stop allocating, and the private methods are documented. |
| 026 | 2026-12-11 | [Code review, part 5: the card battle's scenes](026-code-review-card-battle-scenes.md) | Seven hand-made boxes round a middle become two tested helpers, the board's file is named once, and a compiler check of the XML documentation finds what is left to fix. |
| 027 | 2026-12-11 | [Code review, part 6: the town's and the intros' scenes](027-code-review-town-and-intro-scenes.md) | The town's file is named once, two stale paths in the docs are corrected, about thirty members get their XML documentation, and the worn wood's noise is tested. |
| 028 | 2026-12-11 | [Code review, part 7: the map editor's scenes](028-code-review-map-editor-scenes.md) | `MapEditorScene.cs` (3,329 lines) splits into seven parts of the scene and a layout file, two unused members go, and about fifty members get their XML documentation. |
| 029 | 2026-12-11 | [Code review, part 8: startup and the files at the root of src](029-code-review-startup-and-root-files.md) | The window rules in `DungineGame`, the text fitting in `UiFont` and the image caches in `RoundedShapes` are each written once, diagnostics cost nothing when off, `ConfirmDialog` names the right file, about 60 members are documented and one test is added. |
| 030 | 2026-12-11 | [Code review, part 9: the tests](030-code-review-tests.md) | `TestAppData.Root` replaces 44 copies of the AppData path, 56 file paths become the code's own constants, and the 28 undocumented tests get summaries. This finishes the code review. |
| 031 | 2026-12-11 | [Documentation checked on every build](031-documentation-checked-on-every-build.md) | `GenerateDocumentationFile` is on for every project, so the build stops on a public member with no summary, a missing or wrong `<param>` tag, or a broken `<see cref>`. |
