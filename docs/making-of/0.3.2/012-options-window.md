<!-- 261211_code -->
<!-- 261211_documentation -->

# 012: Options window

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** dungeon screen, AppData, preferences

## The goal

The player should switch smooth movement on and off in the game, not by editing a file. An Options button goes at the bottom of the column left of the dungeon view; it opens a window half the size of the game window, in its middle, with a smooth movement toggle and a Close button.

## What we did

- `overlays.options` in `DungeonCrawlerUI.json` holds the button's and window's words, `windowFraction` (0.5) and `dimOpacity`.
- `DungeonScene.Options.cs` (new) draws the Options button at the foot of the left column, in the same style as the Map and Messages buttons, and the window. The window is centred on the game window and sized as a part of it, then drawn in the screen's design pixels. It has a tick box row (the whole row is clickable) and a Close button. While it is open the screen behind is darkened, nothing behind it takes a click, and keys held do not move the party afterwards.
- The choice is saved as `SmoothMovement` in the player's `preferences.json` (the file the card board and map editor already use), kept apart from the AppData file because a published game never writes AppData. Until the player chooses, `movement.mode` decides; after that their choice does. Switching during a move ends that move at once.

## Decisions and trade-offs

- **Decision:** the choice is remembered, as the first reading of "a setting" said, and it beats the file's setting once made.
- **Decision:** Esc is left to the game's own leave-the-dungeon question; only Close shuts the window.

## Verification

`dotnet test src/Dungine.slnx` passes (445), including tests that the choice is saved and the other preferences survive. The window was drawn off screen and checked in a picture. Not yet checked by the owner on screen.

## What's next

More options can go in the same window.
