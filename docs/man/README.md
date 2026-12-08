<!-- 261206_code -->
<!-- 261208_documentation -->

# Dungine: Manual

For players and for anyone running the game from source. Dungine 0.3.0. It was set up from *TheLight* 0.1.0.0: the town and the card game are *TheLight*'s, carried over as they were, and the dungeon is new. Where something is not finished, this manual says so.

## Contents

1. [Starting the game](#starting-the-game)
2. [The title screen](#the-title-screen)
3. [The town](#the-town)
4. [The dungeon](#the-dungeon)
5. [Design Mode and the map editor](#design-mode-and-the-map-editor)
6. [The card game](#the-card-game)
7. [Voices](#voices)
8. [Debug mode](#debug-mode)
9. [Where things are saved](#where-things-are-saved)

## Starting the game

From source, with the .NET SDK 11.0.100 or later 11.0 installed, run this from the repository root:

```bash
dotnet run --project src/Dungine.csproj
```

A published build is a single executable with `AppData.pak` beside it; run the executable. The first run unpacks `AppData/` beside the game. The game shows the Shovelchick Games logo for three seconds, then the "Powered by Dungine" image, then the title screen, which reads "Dungine v0.3.0". Space, Enter or Start skips both startup screens. A plain click does nothing: click the ponytail on the first to go on to the second, or the right-hand torch on the second to skip.

The title screen is a fixed 1000×700 window. The town and the card board open a resizable window that keeps the shape of the artwork. F11 toggles full screen.

## The title screen

| Button | What it does |
| --- | --- |
| New Game | Shows the INTRO PLACEHOLDER screen; its [CONTINUE] button opens the town (*TheLight*'s, kept as a placeholder). |
| Load Game | Not yet available: there is no saving yet. |
| Settings | Not yet available. |
| Quit | Asks whether to exit. Esc and the window's Close button ask the same question. |

## The town

This is *TheLight*'s town, kept as a placeholder until the owner decides where this game is set. It has eight buildings around a well. Hover over a building to see its name beside the cursor.

| Building | Person |
| --- | --- |
| Donny's Tavern | Donny |
| Treehorn Inn | Treehorn |
| Quintana Temple | Quintana, the priest |
| Walter's Weapons Shop | Walter |
| Maude's Magic Emporium | Maude |
| Bunny's Armor | Bunny |

Two of the eight buildings have no named owner yet. The town follows its own time of day, season and weather:

- **Time of day:** Dawn, Daytime, Twilight, Dusk and Night. Windows and lanterns light up at Dusk and Night, and random patches light at Dawn and Twilight.
- **Weather:** None, Sunny, Windy, Rainy and Thunderstorm. In Winter, Snow and Blizzard replace Rainy and Thunderstorm.
- **Seasons:** Summer (the original), Spring, Fall and Winter.
- **Sound:** birdsong at Dawn and Daytime (Winter has none), crickets at Night, wind, rain, thunder and a temple bell that strikes the local hour (twelve at noon and midnight) and chimes three times every 30 seconds at Dawn and Twilight.

Esc or the window's Close button asks whether to leave town and return to the title screen. In this build the time of day, weather and season change only in [debug mode](#debug-mode).

## The dungeon

Click the well in the middle of the town to show the DUNGEON INTRO PLACEHOLDER screen, then [CONTINUE] to enter the dungeon, the Undercroft below the well. It is a first-person dungeon crawler on a grid: the party (Count Vorhees and Jeffery) moves one cell at a time and turns a quarter turn at a time.

- **The view** on the left shows what is ahead, up to four cells deep, in stone walls that fade into the dark. Doors (arched, oak or steel) and one-way doors show on the walls.
- **Moving:** W, S, A and D to step, Q and E to turn. The arrow keys step forward and back and turn. A gamepad's D-pad and shoulder buttons do the same. There are no buttons to click.
- **Floors and stairs:** three floors come with the source. If there is no floor 1 when the party goes down, a blank 32×32 one, walled only round its edge, is made and saved. Step onto a down stair to go to the floor below, or onto an up stair to go up; the party arrives on the matching stair (or at the floor's start if the floor has none). The up stair of Floor 1 leads back to the town. A down stair with no floor below does nothing but say so.
- **Entrance and exits:** the party starts at the floor's entrance. Stepping onto an exit, under its hanging red EXIT sign, returns you to the town. Some entrances also ask, when you walk back onto them, whether to leave.
- **Keys and teleporters:** step onto a silver key to pick it up; it opens its own door. Stepping onto a teleporter moves the party to its partner.
- **Fights:** stepping onto a combat square opens [the card game](#the-card-game) against its mob. Win and the square stays quiet while you remain in the dungeon; lose and you are put back where you stepped from. There is no fleeing.
- **Signs:** a message on a cell shows on a worn wooden sign on the cell's first wall (north, east, south, then west), or on a signpost if the cell has no wall, and goes to the log when you step in.
- **Torches:** a cell may have a torch on the wall of any of its sides. The flame flickers, and its warm light brightens the walls, floor and ceiling within three cells.
- **The map:** in [debug mode](#debug-mode) a top-down map of the level shows under the compass box, with the party's cell in gold and a pale mark on the side it faces.
- **The compass box** says which way the party faces. **The log** under the view names the floor and shows the latest messages, such as when a wall is in the way.
- **Leaving:** Esc or the window's Close button asks whether to leave the dungeon and return to the title screen.

This is the first of the game's styles and only a basic interface. Pits, chutes, turn tables, seals, chests and special events can be placed on a floor in the editor, but the crawler does not act on them, and a hidden door works as an ordinary door.

## Design Mode and the map editor

Design Mode is for making the dungeon's floors. The editor takes the window to 1440×920 (or what the desktop has room for) and keeps it there: it cannot be resized or made full screen until the editor is closed, which puts the window back. Turn it on by clicking the left torch on the Powered by Dungine startup screen; it stays on until the game exits and is not saved.

In the dungeon, click the upper-left corner of the view (a square of 40 design pixels) to open the **Dungeon Crawler Map Editor**. Its CLOSE button, at the bottom of the left-hand column, returns you to the dungeon on the same floor and square; if any floor has unsaved edits it first asks you to save, discard or cancel. With unsaved edits and nothing selected, Esc does the same; otherwise it asks whether to leave the dungeon.

- **The grid** is 32×32 cells and as tall as the window; a smaller floor is centred in it. Walls are black lines (2 pixels on the outside), doors are lines with arrows (one-way doors point the way they open; hidden doors are blue), and each kind of cell has its own tile and symbol, shown beside its tick boxes when a square is selected. The mouse wheel over the grid zooms: forward zooms in on the square under the pointer, down to 8×8, and back zooms out to the whole grid. While zoomed in, hold the right mouse button on the grid and drag to move it, a square at a time.
- **Painting:** pick the **darkness** icon with no square selected, then hold the left button and drag across the grid to darken every square you pass. Starting the drag on a dark square erases darkness instead.
- **Clearing a square:** select it and press Delete (or Backspace). After a question, everything on the square goes, including the walls and doors on its sides; the outer wall, walls beside inaccessible squares and the entrance stay.
- **Entrance and exit:** select a square and click the green **IN** icon to move the entrance, where the party starts, to it (a floor always has one), or the green **OUT** icon to place or remove an exit, which takes the party back to the town.
- **Entrance settings:** while IN is picked, or the entrance square is selected, the right column offers **Allow exit** (walking back onto the square asks whether to return to town), **Show exit sign** (the hanging EXIT sign is over it), **Exit sign lit** and **Exit sign swing**. Click a box or its words.
- **The mini-map** at the top left shows the whole floor. While the grid is zoomed in, a red outline on it marks the part you are looking at.
- **The floor list** opens from the box under the mini-map and shows every floor in `AppData/DungeonCrawler/DungeonMap/` as "FLOOR #"; when they do not all fit, turn the mouse wheel over the list or drag its scroll bar. Click a name to show that floor; a floor with unsaved edits keeps them and is marked "*". "+" left of the box asks whether to insert a blank floor above or below the shown one, and how many cells across and down (up to 32; hold a triangle to run through the numbers), then renumbers the floors after it (floors run from 1 to 99); "-" right of the box removes the shown floor and its file. Both ask first, and ask you to save or discard unsaved edits.
- **SAVE**, right of "-", is grey while there is nothing to save. When a floor has unsaved edits it turns light green; click it and it asks, then writes every floor with unsaved edits back to its file. The window's own Close button does not warn about unsaved edits.
- **Pointing at a cell** lists what is known about it in a tooltip. **The options** are always in the left column, under the floor controls. Either click a square and then an option, or click an option and then each square it goes on (for a door or light source, tick its sides first; clicking a square that has it takes it off). Click the selected square or the picked icon again, or press Esc, to let go. The visible two-way door's icon is the large one: click it and pick its sides (N, W, E, S) and door style under **COMPONENTS** right of the grid. A light circles the selected square and the options in use. The options are: four kinds of door (visible or hidden, two-way or one-way) for each side, stairs up or down, **light source** (tick N, E, S and W, any number together, for a torch on each side's wall), darkness, magic seal, inaccessible, pit, chute, rotator (clockwise or counter-clockwise), message, comment, key, combat (a drop-down of RANDOM and every mob), special event, and teleporter start and end. A teleporter that is selected shows a dark green line to its other end. Esc steps back: it closes a drop-down, then a text box, then the selection.
- **Where edits go:** when the game runs from a build or a publish inside the source tree, the floors are `src/AppData/DungeonCrawler/DungeonMap/` itself: the dungeon plays them and the editor's SAVE, "+" and "-" change them (SAVE says "TO SOURCE"). Commit them to keep them. A copy of the game with no source around it uses the `AppData/` folder beside it and says so.

**Quitting on a Mac:** Dungine > Quit Dungine, Cmd+Q and the Dock's Quit exit at once, without asking, and unsaved floor edits are lost. The window's Close button still asks first.

## The card game

The card game is *TheLight*'s: *Queen of the Darkness*'s, with Shards. You reach it by stepping onto a combat square in the dungeon; the square names a mob or picks one at random. Count Vorhees is the player with a 40-card Purple and White deck. He has no voice yet, so clicking his portrait says nothing.

- **Goal.** Each side starts with 20 life. Reduce the other side's life to 0, or make it unable to draw from an empty deck.
- **A turn** goes through the Start, Draw, Shard, Primary, Combat, Secondary, Cleanup and End phases. You draw one card; hand size is 7.
- **Shards.** In the Shard phase, drag a card from your hand onto your portrait to put it into the Shardwell. That raises your Shardwell and shards to spend by 1, and the shards can be spent the same turn. The Shardwell fills back up at the start of your turn. The Deck, Shard and Life counters are on your portrait; hover over one for what it shows.
- **Colour circles.** Six circles sit between your Deck and Shards counters, one for each colour. A circle is dim until its colour is lit.
- **Casting and combat.** Drag a card from the hand to a slot to cast it. Creatures cannot attack the turn they arrive. Interrupts can be cast at any time and resolve newest first; rituals are cast on your own turn. Right-click a card to enlarge it. The hand sorts by Name, Color, Cost, Type, Attack, Defense or Rarity with the button at the bottom of the screen.
- **Keywords:** Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain. Their reminder texts are in `AppData/Card/Keywords.json`.
- **Leaving.** In a dungeon fight, Esc asks whether to leave the dungeon for the title screen. When the game ends, its button returns you to the dungeon.

## Voices

Characters speak without recorded speech. On the card board, click a portrait to hear the character say one of its lines, shown as a caption beside the portrait. Each voice in `AppData/Game/Voices.json` chooses an engine:

- **Babble:** one short blip per letter. It has a voice but no words.
- **Formant:** robotic but understandable speech built from the spelling of the words, with stress, melody and rhythm. Words that sound wrong can be added, spelt out sound by sound, to `AppData/Game/Pronunciations.json`.

The voices are Zombie and LadyLight (formant) and Rat and Bat (babble). A separate arena-style announcer, set up in `AppData/Game/Announcer.json`, calls out debug mode and design mode when each is switched on. Every setting is documented in the [AppData guide](../../src/AppData/README.md). Voices were set by reading the numbers, not by ear, so expect to tune them.

## Debug mode

Debug mode lets you change the town without waiting. Turn it on by clicking the shovel head on the Shovelchick Games logo, the first startup screen. It stays on until the game exits and is not saved. (On the startup screens a plain click does nothing: click the ponytail on the first to go on to the second, or the right-hand torch on the second to skip, or press Space, Enter or Start to skip both.)

In town, click a chimney:

| Chimney | Cycles |
| --- | --- |
| Upper-left building | Time of day: Dawn, Daytime, Twilight, Dusk, Night, then back to Dawn. |
| Upper-right workshop | Weather: Sunny, Windy, Rainy, Thunderstorm, None (Snow and Blizzard in Winter). |
| Lower-left building | Season: Summer, Spring, Fall, Winter. |

In the dungeon, debug mode also shows the map of the level (see [The dungeon](#the-dungeon)). Design Mode is turned on separately; see [Design Mode and the map editor](#design-mode-and-the-map-editor). A label shows the current time and weather in town, and the chimneys pulse white. Restart the game to turn debug mode off.

## Where things are saved

Player preferences, such as the phase-triangle toggle, are saved to `preferences.json` in the `TheVampireAndHisDog` folder of your application-data folder (the folder keeps the game's earlier name so that saved preferences still load). The game never writes to `AppData/` after unpacking it.

For problems, see [Troubleshooting](../TROUBLESHOOTING.md).
