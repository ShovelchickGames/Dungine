<!-- 261206_code -->
<!-- 261211_documentation -->

# Dungine: Manual

For players and for anyone running the game from source. Dungine 0.3.2. It was set up from *TheLight* 0.1.0.0: the town and the card game are *TheLight*'s, carried over as they were, and the dungeon is new. Where something is not finished, this manual says so.

## Contents

1. [Starting the game](#starting-the-game)
2. [The title screen](#the-title-screen)
3. [The Dudeburg story and the town](#the-dudeburg-story-and-the-town)
4. [The dungeon](#the-dungeon)
5. [Overlays and options](#overlays-and-options)
6. [Design Mode and the map editor](#design-mode-and-the-map-editor)
7. [The card game](#the-card-game)
8. [Voices](#voices)
9. [Debug mode](#debug-mode)
10. [Where things are saved](#where-things-are-saved)

## Starting the game

From source, with the .NET SDK 11.0.100 or later 11.0 installed, run this from the repository root:

```bash
dotnet run --project src/Dungine.csproj
```

A published build is a single executable with `AppData.pak` beside it; run the executable. The first run unpacks `AppData/` beside the game. The game shows the Shovelchick Games logo for four seconds, in which "Software" becomes "Games" and the name turns orange, then the "Powered by Dungine" image, then the title screen, which reads "Dungine v0.3.2". Space, Enter or Start skips both startup screens. A plain click does nothing: click the ponytail on the first to go on to the second, or the right-hand torch on the second to skip.

The title screen is a fixed 1000×700 window. The town and the card board open a resizable window that keeps the shape of the artwork. F11 toggles full screen.

## The title screen

| Button | What it does |
| --- | --- |
| New Game | Plays the Dudeburg story, then opens the town (see below). |
| Load Game | Not yet available: there is no saving yet. |
| Settings | Not yet available. |
| Quit | Asks whether to exit. Esc and the window's Close button ask the same question. |

## The Dudeburg story and the town

New Game plays the story of Dudeburg, in two scrolling parts with watercolour pictures of the town and its well. A synthesized narrator reads it aloud, and the text follows the narration. A [SKIP] button takes you to the town early. Once the story ends, the town opens.

The town is *TheLight*'s, kept as a placeholder until the owner decides where this game is set. It has eight buildings around a well. Hover over a building to see its name beside the cursor.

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

- **The view** fills the height of the window and sits on the right, with nothing else on the screen. It shows what is ahead, up to four cells deep, in stone walls that fade into the dark. Doors (oak or steel) and one-way doors show on the walls.
- **Moving:** W, S, A and D to step, Q and E to turn. The arrow keys step forward and back and turn. A gamepad's D-pad and shoulder buttons do the same. There are no buttons to click.
- **Floors and stairs:** two floors, Floor01 and Floor02, come with the source. If there is no floor 1 when the party goes down, a blank 32×32 one, walled only round its edge, is made and saved. Step onto a down stair to go to the floor below, or onto an up stair to go up; the party arrives on the matching stair (or at the floor's start if the floor has none). The up stair of Floor 1 leads back to the town. A down stair with no floor below does nothing but say so.
- **Entrance and exits:** the party starts at the floor's entrance. Stepping onto an exit, under its hanging red EXIT sign, returns you to the town. Some entrances also ask, when you walk back onto them, whether to leave.
- **Keys and teleporters:** step onto a silver key to pick it up; it opens its own door. Stepping onto a teleporter moves the party to its partner.
- **Fights:** zombies or a skeleton rise from the dirt, and stepping onto a combat square opens [the card game](#the-card-game) against its mob. Win and the square stays quiet while you remain in the dungeon; lose and you are put back where you stepped from. There is no fleeing.
- **Signs:** a message on a cell shows on a worn wooden sign on the cell's first wall (north, east, south, then west), or on a signpost if the cell has no wall. The Messages button shows a short list of what has happened on the visit, beside the view (see [Overlays](#overlays-and-options)).
- **Torches:** a cell may have a torch on the wall of any of its sides. The flame flickers, and its warm light brightens the walls, floor and ceiling within three cells.
- **The map:** a top-down map of the level is hidden when the screen opens (`showMap` in `Genre/DungeonCrawler/UI/DungeonCrawlerUI.json`). The Map button shows it as a transparent overlay in the view's upper corner, and the Messages button shows the list of events the same way.
- **Leaving:** Esc or the window's Close button asks whether to leave the dungeon and return to the title screen.

This is the first of the game's styles and only a basic interface. Pits, chutes, turn tables, seals, chests and special events can be placed on a floor in the editor, but the crawler does not act on them, and a hidden door works as an ordinary door.

## Overlays and options

- **Doors:** the doors are oak or steel, drawn as double doors with a matching wooden or steel frame. In Classic + and Modern a door swings open before the party steps through it, inward or outward as the map editor's "Opens inward" and "Opens outward" say, or away from the party if neither is ticked; in Classic it opens at once. A door that has swung open stays open for the rest of the visit to the floor. Open doors are not saved, so they are shut again after a new game or a return from the map editor.
- **Torches** flicker on their own timing, and their flames are layered and sway out of step. The light is warm, amber-orange.
- **Map and Messages** are the two buttons in the dungeon's left column. Each shows a transparent overlay in the view's upper corners: the Map button the level's top-down map, and the Messages button a short list of what has happened on the visit (a floor entered, a locked door, a key taken, a sign, a stair, a fight won or lost).
- **Options** is the button at the bottom of the left column. It opens a window with a graphics slider of three stops, from left to right:
  - **Classic** (the default): torches and the exit sign change once a second, and steps, turns and doors change at once.
  - **Classic +**: torches, the exit sign, steps, turns and doors change 12 times a second, and steps, turns and doors are animated.
  - **Modern**: the same, 60 times a second.
  
  The slider's choice is remembered, and Close shuts the window.

## Design Mode and the map editor

Design Mode is for making the dungeon's floors. Turn it on by clicking the left torch on the Powered by Dungine startup screen; it stays on until the game exits and is not saved. The editor takes the window to 1440×920 (or what the desktop has room for) and keeps it there: it cannot be resized or made full screen until the editor is closed, which puts the window back.

In the dungeon, click the upper-left corner of the view (a square of 40 design pixels) to open the **Dungeon Crawler Map Editor**. Its CLOSE button, at the bottom of the left-hand column, returns you to the dungeon on the same floor and square; if any floor has unsaved edits it first asks you to save, discard or cancel. With unsaved edits and nothing selected, Esc does the same; otherwise it asks whether to leave the dungeon.

The first time the editor opens, a question asks "Would you like a short tutorial?", with SHOW ME and NO THANKS. It is asked once. The **HELP** button at the bottom left opens the tutorial at any time: 24 pages, each with an animation and, for a page about one part of the screen, a light on that part.

- **Floors:** the numbered tabs under the floor bar show every floor in `NonameWorld.cart/Genre/DungeonCrawler/Dudeburg/DungeonMap/` (or its copy in `AppData/`, when the game runs without the source); click one to show it. A floor with unsaved edits is marked "*". When the floors do not all fit, the tabs show those round the shown floor, with "<" and ">" at the ends. The box with the floor's name is a drop-down for long lists. "+" asks whether to insert a blank floor above or below the shown one, and how many cells across and down (up to 32); "-" removes the shown floor and its file. Both ask first, and ask you to save or discard unsaved edits. Floors run from 1 to 99.
- **Grid:** 32×32 cells, as tall as the window; a smaller floor is centred in it. Walls are black lines (2 pixels on the outside), doors are lines with arrows (one-way doors point the way they open; hidden doors are blue). The mouse wheel over the grid zooms, down to 8×8, and back out to the whole grid. While zoomed in, hold the right mouse button on the grid and drag to move it, a square at a time. The **mini-map** at the top left shows the whole floor; while the grid is zoomed in, a red outline on it marks the part you are looking at.
- **Palette:** four tabs list the tiles to paint with. **FLOOR** and **CEILING** list the floor and ceiling textures. **WALLS** lists the open edge, the walls and the doors; a wall or door is painted on the side of a square nearest the pointer, which lights orange as you move. **OBJECTS** is the older list of options described below. Click a tile to pick it; picking it again puts it down.
- **Tools:** **SELECT** (a click selects a square), **PAINT** (a click or drag puts the picked tile on each square crossed), **ERASE** (puts back the plain floor, ceiling or edge), **RECT** (drag out a block; on WALLS the walls or doors go round its outline, so a whole room takes one drag), **FILL** (paints the joined squares of one floor or ceiling tile; it does not work on WALLS) and **PICK** (takes the tile of a square or side as the one to paint with). The keys are S, P, E, R, F and I, while nothing is being typed. Esc goes back to SELECT.
- **Undo and redo:** the UNDO and REDO buttons, or Cmd or Ctrl+Z, Shift+Cmd+Z and Cmd+Y. A drag, a rectangle or a typed word is one step. Undoing back to what is saved clears the "*".
- **Inspector:** the right column shows a selected square's floor, ceiling and four sides, then its OBJECTS: signs, combats, warps, keys and the rest. Each object has an "x" to remove it and a row for each of its properties. "+ ADD OBJECT" lists the types; a warp or a key then waits for a click on the grid (Esc cancels). A warp's far end shows on its own square as "WARP FROM x, y". A change the editor would drop is refused with "NOT ALLOWED HERE".
- **Entrance and exit:** select a square and click the green **IN** icon to move the entrance, where the party starts, to it (a floor always has one), or the green **OUT** icon to place or remove an exit, which takes the party back to the town. While IN is picked, or the entrance square is selected, the right column offers **Allow exit** (walking back onto the square asks whether to return to town), **Show exit sign** (the hanging EXIT sign is over it), **Exit sign lit** and **Exit sign swing**. Click a box or its words.
- **SAVE**, right of "-", is grey while there is nothing to save. When a floor has unsaved edits it turns light green; click it and it asks, then writes every floor with unsaved edits back to its file (SAVE says "TO SOURCE" when the floors are in the source tree). The window's own Close button does not warn about unsaved edits.
- **Pointing at a cell** lists what is known about it in a tooltip.
- **The OBJECTS tab and the older options:** the options from earlier versions still work beside the inspector. Click a square and then an option, or click an option and then each square it goes on (for a door or light source, tick its sides first; clicking a square that has it takes it off). The visible two-way door's sides and style are under **COMPONENTS**, right of the grid. The options are: four kinds of door (visible or hidden, two-way or one-way) on each side, stairs up or down, **light source** (tick N, E, S and W, any number together, for a torch on each side's wall), darkness, magic seal, inaccessible, pit, chute, rotator (clockwise or counter-clockwise), message, comment, key, combat (a drop-down of RANDOM and every mob), special event, and teleporter start and end. A selected teleporter shows a dark green line to its other end. Esc steps back: it closes a drop-down, then a text box, then the selection.
- **Where edits go:** when the game runs from a build or a publish inside the source tree, the floors are `NonameWorld.cart/Genre/DungeonCrawler/Dudeburg/DungeonMap/` itself: the dungeon plays them and the editor's SAVE, "+" and "-" change them. Commit them to keep them. A copy of the game with no source around it uses the `AppData/` folder beside it and says so.

**Quitting on a Mac:** Dungine > Quit Dungine, Cmd+Q and the Dock's Quit exit at once, without asking, and unsaved floor edits are lost. The window's Close button still asks first.

## The card game

The card game is *TheLight*'s: *Queen of the Darkness*'s, with Shards. You reach it by stepping onto a combat square in the dungeon; the square names a mob or picks one at random. Count Vorhees is the player with a 40-card Purple and White deck. He has no voice yet, so clicking his portrait says nothing.

- **Goal.** Each side starts with 20 life. Reduce the other side's life to 0, or make it unable to draw from an empty deck.
- **A turn** goes through the Start, Draw, Shard, Primary, Combat, Secondary, Cleanup and End phases. You draw one card; hand size is 7.
- **Shards.** In the Shard phase, drag a card from your hand onto your portrait to put it into the Shardwell. That raises your Shardwell and shards to spend by 1, and the shards can be spent the same turn. The Shardwell fills back up at the start of your turn. The Deck, Shard and Life counters are on your portrait; hover over one for what it shows.
- **Colour circles.** Six circles sit between your Deck and Shards counters, one for each colour. A circle is dim until its colour is lit.
- **Casting and combat.** Drag a card from the hand to a slot to cast it. Creatures cannot attack the turn they arrive. Interrupts can be cast at any time and resolve newest first; rituals are cast on your own turn. Right-click a card to enlarge it. The hand sorts by Name, Color, Cost, Type, Attack, Defense or Rarity with the button at the bottom of the screen.
- **Keywords:** Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain. Their reminder texts are in `Engine.pak/Genre/CardBattle/Card/Keywords.json`.
- **Leaving.** In a dungeon fight, Esc asks whether to leave the dungeon for the title screen. When the game ends, its button returns you to the dungeon.

## Voices

Characters speak without recorded speech. On the card board, click a portrait to hear the character say one of its lines, shown as a caption beside the portrait. Each voice in `NonameWorld.cart/Audio/Voice/` chooses an engine:

- **Babble:** one short blip per letter. It has a voice but no words.
- **Formant:** robotic but understandable speech built from the spelling of the words, with stress, melody and rhythm. Words that sound wrong can be added, spelt out sound by sound, to `Engine.pak/Game/Audio/Voice/Pronunciation.json` (shared by every game) or the cart's `NonameWorld.cart/Audio/Voice/Pronunciation.json`.

The voices are the Dudeburg narrator, Zombie and LadyLight (formant) and Rat and Bat (babble). A separate arena-style announcer, set up in `Engine.pak/Game/Audio/Voice/CheatCode.json`, calls out debug mode and design mode when each is switched on. Every setting is documented in the [AppData guide](../../Engine.pak/README.md). Voices were set by reading the numbers, not by ear, so expect to tune them.

## Debug mode

Debug mode lets you change the town without waiting. Turn it on by clicking the shovel head on the Shovelchick Games logo, the first startup screen. It stays on until the game exits and is not saved. (On the startup screens a plain click does nothing: click the ponytail on the first to go on to the second, or the right-hand torch on the second to skip, or press Space, Enter or Start to skip both.)

In town, click a chimney:

| Chimney | Cycles |
| --- | --- |
| Upper-left building | Time of day: Dawn, Daytime, Twilight, Dusk, Night, then back to Dawn. |
| Upper-right workshop | Weather: Sunny, Windy, Rainy, Thunderstorm, None (Snow and Blizzard in Winter). |
| Lower-left building | Season: Summer, Spring, Fall, Winter. |

Design Mode is turned on separately; see [Design Mode and the map editor](#design-mode-and-the-map-editor). A label shows the current time and weather in town, and the chimneys pulse white. Restart the game to turn debug mode off.

## Where things are saved

Player preferences, such as the phase-triangle toggle and whether the map editor's tutorial has been offered, are saved to `preferences.json` in the `Dungine` folder of your application-data folder (`preferencesFolder` in `Game/Game.json`; a game's cart may name its own). Preferences saved by a build before 0.3.2 are in a folder with the game's earlier name; copy `preferences.json` from there to start with them. The game never writes to `AppData/` after unpacking it.

For problems, see [Troubleshooting](../TROUBLESHOOTING.md).
