<!-- 261208_code -->
<!-- 261208_documentation -->

# 036: Combat squares play a card game

- **Date:** 2026-12-08
- **Status:** Done, waiting for the owner's check on screen
- **Area:** Gameplay, dungeon crawler, card board

## The goal

Stepping onto a combat square in the dungeon opens the card game, a game is played, and play returns to the dungeon.

## What we did

The map editor already saved `combat` on a square (a mob, or `Random`), and the crawler ignored it. Now the crawler reads it (`DungeonFloor.CombatAt`), picks the opponent (`src/Rules/DungeonCombat.cs`) and shows the card board over the dungeon. The board takes a `BoardEncounter`: one opponent, and its own words on the button that ends the game. The dungeon is kept underneath, so the floor, keys and message log are as they were when the board closes. The words are in `combat` in `DungeonCrawlerUI.json`.

## Decisions and trade-offs

No rules for winning or losing a dungeon fight existed, so these defaults were chosen. They are for the owner to change.

- **A win:** the square does not fight again while the party stays in the dungeon. Leaving the dungeon, or opening the map editor, brings every fight back.
- **A loss:** the party is put back on the square it stepped from, and the fight is still there. A party that arrived from another floor stays where it is. Sending the party to town was rejected as too harsh while nothing can be saved.
- **Each fight is fresh:** the player is the one in `Match.json` (Count Vorhees), with full life and a new shuffle.
- **No fleeing:** Esc during a fight still asks whether to leave the dungeon for the title screen.
- **Hosting:** the board runs inside `DungeonScene` rather than replacing it, which would have meant saving and rebuilding the dungeon's state.

## Verification

The solution built with no warnings and all 366 tests passed, four of them new. An offscreen run stepped onto a Rats square, lost and then won (the winner was set directly, not played out), and the pictures showed the board, the result button and the dungeon again. No full game was played by hand.

## What's next

The owner's check on screen. No shipped floor has a combat square yet; one is placed with the map editor's COMBAT option.
