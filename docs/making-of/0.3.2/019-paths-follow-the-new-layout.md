<!-- 261211_code -->
<!-- 261211_documentation -->

# 019: Paths follow the new layout

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** content, tooling, docs

## The goal

Chapter 018 moved the data into `Engine.pak/` and the first game's own files into `NonameWorld.cart/`, but the code, the data files and the tests still read the old `AppData` paths, and 196 of 451 tests failed. The game had to run again from the new layout.

## What we did

- Every path the code, the JSON files and the tests name now follows the layout: `Genre/CardBattle/{Card,Effects,GameBoard,Set,Rules.json,Match.json}`, `Genre/DungeonCrawler/…`, `World/Dudeburg/…`, `Game/Intro/{Flow.json,SGIntro,StudioLogo,TitleScreen}` and `Actor/Character` (was `Actor/Everwoven`). `Dialog.json` is read as `Messages.json` and `Announcer.json` as `Game/Audio/Voice/CheatCode.json`, as the earlier commits renamed them. The town's sounds are read from `Game/Audio/SoundEffect/`.
- Until carts are loaded at run time, `src/Dungine.csproj` copies `Engine.pak/` and then `NonameWorld.cart/` into the same `AppData` (the cart's README left out), and the publish pack stages both, so a cart file replaces an engine file of the same path.
- The map editor keeps floors in the cart in a source tree (`GameData` resolves a kept folder to the cart when the cart holds it).
- `Rules.json` and `DungeonIntro.json` were in both folders; the engine copies are gone and the cart's stay.
- The pronunciation dictionary is two files: `Game/Audio/Voice/Pronunciation.json` (engine) and `Audio/Voice/DudeburgIntro-Pronunciation.json` (cart, the words `Narrator.md` needs), loaded in that order by `PronunciationSettings.Load`, with the narrator's `Game/Intro/Pronunciations.json` laid over both for the intro.
- The retired Dungine splash scene (`DungineIntroScene`, `DungineSettings`, `SceneId.DungineIntro`) is deleted, with the mentions of its files.
- The two guides, the README, the FAQ, the troubleshooting page, the manual and the conventions now describe the new layout.

## Decisions and trade-offs

- **Decision:** fix the code to the layout, not the layout to the code. Files stay where the owner put them.
- **Decision:** a build-time copy stands in for cart loading, so nothing in the code has to know about carts yet. Real loading (the player picks a cart, laid over the engine at run time) will replace it.
- **Decision:** where a file existed in both folders, the cart's copy won, because the game's version is the one meant to be played.

## Verification

`dotnet build src/Dungine.slnx` has no warnings and `dotnet test` passes, 451 of 451. A script also checked that every path a JSON file names exists in the two folders joined. The game was not launched.

## What's next

Tidy the remaining names (`DudeburgIntro-Pronunciation.json`, `Dudeburg-Voice.json`), decide where `Game/Intro/Intro.json`, which names the cart's story, belongs, and load a chosen cart at run time.
