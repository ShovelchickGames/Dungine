<!-- 261208_code -->
<!-- 261208_documentation -->

# 021: Entrance and exit

- **Date:** 2026-12-08
- **Status:** Done, except the check on screen
- **Area:** tooling, gameplay

## The goal

The owner asked for two icons: **Entrance**, green with a white IN, where the player starts, and **Exit**, green with a white OUT, which goes back to town for now.

## What we did

- The entrance is the floor's existing `start`, now shown on the grid and moved by clicking its icon.
- An exit is a new cell kind, `X` in the map. The crawler leaves for the town when the party steps onto it.

## Decisions and trade-offs

- **Decision:** a floor has exactly one entrance, so it can be moved but not removed; it keeps the way the party faces.
- A floor can have several exits. An exit cannot share the entrance's square.
- Like stairs, exits are not drawn in the first-person view.

## Verification

`dotnet test`: all 334 tests passed. The tiles were checked in pictures of the editor drawn off screen. Leaving by an exit was not tried in the game.

## What's next

The owner tries them.
