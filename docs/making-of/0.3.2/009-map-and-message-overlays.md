<!-- 261211_code -->
<!-- 261211_documentation -->

# 009: Map and message overlays

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** gameplay, UI

## The goal

Two buttons in the empty column to the left of the dungeon view: a Map button that shows a transparent overview of the floor in the view's upper-right corner, and a Messages button that shows the floor's name and the latest messages in its upper-left corner.

## What we did

- New `DungeonScene.Overlays.cs` (the scene is now `partial`) holds the buttons, their pictures, the click handling and the messages overlay. The map is the existing `DrawMap`, now drawn with the map's own opacity.
- The message log from before 0.3.1 chapter 018 is back as a short list: the entry message of a floor, a wall or locked door in the way, a key taken, a message on a square, a stair climbed or sealed, and a fight won or lost.
- `DungeonCrawlerUI.json` holds it all: `showMap` and `overlays.showMessages` (what shows when the screen opens), `map.opacity`, `overlays.buttons`, `overlays.messages` (place, size, lines, opacity, colours) and `overlays.text` (the words).

## Decisions and trade-offs

- **Decision:** the messages are collected whether or not the overlay is on, so turning it on shows what happened.
- **Decision:** the on/off state is kept for the life of the screen, starting from the AppData settings, not in the player's preferences file. It starts off again after the editor or a return to town.

## Verification

`dotnet build` and `dotnet test src/Dungine.slnx` pass (434). Not yet checked by the owner on screen.

## What's next

Tune the opacity, the sizes and the button pictures once seen in the dungeon.
