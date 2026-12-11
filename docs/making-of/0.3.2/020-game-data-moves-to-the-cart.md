<!-- 261211_code -->
<!-- 261211_documentation -->

# 020: Game data moves to the cart

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** content, tooling, docs

## The goal

An audit of `Engine.pak/` and `NonameWorld.cart/` found game-specific data in the engine. The rule: the engine holds what every game of a genre would use, and the cart what belongs to one game.

## What we did

- The town sounds (`Wind`, `Rain`, `Thunder`, `Birds`, `Crickets`, `DawnBirds`, `Bell`) moved to `NonameWorld.cart/Audio/SoundEffect/`.
- The engine's `Pronunciation.json` keeps only common words; the game's words (zombie, brains, skitter and the like) moved to `NonameWorld.cart/Audio/Voice/Pronunciation.json`. `PronunciationSettings.Load` joins the engine's file, the cart's two files and any narrator file, in that order.
- The Dudeburg intro's `Intro.json` and its narrator pronunciations moved to `NonameWorld.cart/World/Dudeburg/Intro/`, beside the story and the watercolors.
- The flow is split: the engine's `Game/Intro/Flow.json` lists only the intro every game shows (`StudioLogo`, which holds the Shovelchick Games logo and "Powered by Dungine"), and the cart's `Game/Flow.json` the rest. `FlowSettings.Load` joins and checks them.
- The window title, the title screen's text (`titleText`, new) and the preferences folder are in `Game/Game.json`. The engine's copy holds neutral defaults and the cart's copy replaces it. The preferences folder is `Dungine`; every other mention of the series' earlier game in the live data and guides is gone.

## Decisions and trade-offs

- **Decision:** the cart replaces a whole file of the same path, so `Game/Game.json` is in both, with the window sizes repeated. A merge of the two would avoid that, but a cart would then depend on knowing what the engine's file holds.
- **Decision:** the preferences folder is now `Dungine`. Preferences saved by earlier builds (in a folder named after the game's earlier name) are no longer read; copy `preferences.json` across to keep the tutorial and phase-triangle choices.

## Verification

`dotnet build` has no warnings and `dotnet test` passes, 451 of 451, from a clean `AppData` in the test output. Every file a JSON file names exists in the two folders joined. The game was not launched.

## The dungeon's floors

The starting floor and the floors folder were named in the engine's dungeon UI and map editor files. They are now `floor` and `floorsFolder` in the cart's `Genre/DungeonCrawler/DungeonGame.json`, read by the dungeon and the editor through `DungeonGameSettings`.

## What's next

Tidy the remaining file names, and load a chosen cart at run time.
