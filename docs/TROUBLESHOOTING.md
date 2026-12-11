<!-- 261206_code -->
<!-- 261208_documentation -->

# Dungine: Troubleshooting

## The build fails

Check that the .NET SDK is 11.0.100 or a later 11.0 feature band (`dotnet --version`; `global.json`). Warnings are treated as errors here, so fix any warning the build names.

## The game says a setting is missing or wrong

A missing or misspelled setting is an error that names the file. Open that file in `AppData/` and fix the named field. File names are case-sensitive on macOS and Linux.

## A published game shows old data

The game unpacks `AppData.pak` only the first time it runs and then reads the `AppData/` folder beside it. After installing a new build over an old one, delete that `AppData/` folder so the new pack unpacks.

## Debug mode does not turn on

On the Shovelchick Games logo (the first startup screen) click the shovel head. Debug mode then lasts until the game exits. Old `debug.mode` files are ignored.

## Design mode does not turn on

On the Powered by Dungine screen (the second startup screen) click the left torch. Design mode then lasts until the game exits. Old `design.mode` files are ignored. In design mode, start the dungeon from the town's well as usual and click the upper-left corner of its view (40 design pixels) to open the Dungeon Crawler Map Editor; its CLOSE button returns to the dungeon.

## No sound

With no audio device the game stays quiet. Town ambience pauses when the window loses focus. Character voices play only when a portrait on the card board is clicked, and the announcer speaks only when debug or design mode is switched on.

## A voice mispronounces a word

Add the word to `AppData/Game/Audio/Voice/Pronunciation.json`, spelled out sound by sound (see the [Engine.pak guide](../Engine.pak/README.md)). No rebuild is needed beyond copying the file beside the game.

## New Game opens the town, not a match

That is how *TheLight* left it. To play a match, go down the town's well and step onto a combat square. See [Known issues](KNOWN-ISSUES.md).

## Esc asks a question I did not expect

Esc and the window's Close button ask the screen's own question: exit on the title screen, leave town in the town, leave the dungeon in the dungeon (a fight included). In the map editor, Esc first closes what is open, then asks about unsaved edits; the window's Close button does not. On a Mac, Quit Dungine and Cmd+Q exit without asking.

## My edits to a floor are not in the project

After SAVE the editor says where the floor went. "TO SOURCE" means `NonameWorld.cart/Genre/DungeonCrawler/Dudeburg/DungeonMap/`. "TO THIS GAME ONLY" means the game is not inside the source tree, and the floor is in the `AppData/` folder beside it; copy it into the project by hand. A build or publish made before 2026-12-07 still saves beside itself: make it again.

## A torch or sign I added does not show in the dungeon

A torch shows only on a side of its cell that is a wall, and a sign only on the cell's first wall (north, east, south, west) or on a signpost if the cell has none. Check that the floor was saved (the editor says SAVED) and that the running game reads the folder you saved into.
