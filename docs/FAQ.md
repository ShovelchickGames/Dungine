<!-- 261206_code -->
<!-- 261208_documentation -->

# Dungine: Frequently Asked Questions

## What is Dungine?

A game from Shovelchick Games, grown from *The Vampire and his Dog*, game 8 in its series, and built on the engine and content of *TheLight* 0.1.0.0. Its first iteration closed at version 0.2.3.0, Dungine 0.3.0 closed on 2026-12-08, 0.3.1 closed on 2026-12-11, and 0.3.2 opened that day. See the [README](../README.md).

## What is the story?

Not decided yet.

## Can I play a match?

Yes. Step onto a combat square in the dungeon and the card game opens against its mob. The town does not lead to a match. See the [manual](man/README.md#the-card-game).

## Where is the game's data?

In `Engine.pak/`. It defines the game; the source is the engine. See the [Engine.pak guide](../Engine.pak/README.md).

## What can I do in the dungeon?

Walk its floors, take stairs and exits, pick up keys and open their doors, use teleporters, read signs and fight on combat squares. The [manual](man/README.md#the-dungeon) has the keys.

## How do I edit the dungeon's floors?

Turn on Design Mode (click the left torch on the Powered by Dungine startup screen; it lasts until the game exits), start the dungeon from the town's well and click the upper-left corner of the view. The [manual](man/README.md#design-mode-and-the-map-editor) explains the editor.

## Where did my edited floor go?

When the game runs from a build or a publish inside the source tree, the editor saves to `NonameWorld.cart/Genre/DungeonCrawler/Dudeburg/DungeonMap/` and the game plays those same files. A copy of the game with no source around it saves in its own `AppData/` folder, and the editor says so.
