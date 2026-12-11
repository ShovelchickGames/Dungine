<!-- 261206_code -->
<!-- 261211_documentation -->

# Dungine: Known issues

Last updated 2026-12-11, when Dungine 0.3.1 closed.

## Map editor

- **The window's Close button does not warn about unsaved floor edits.** It asks only whether to leave. CLOSE and Esc do ask about them.
- **Mac Quit discards unsaved floor edits.** Quit Dungine, Cmd+Q and the Dock's Quit exit at once, without asking.
- **The mini-map is small.** Its cells are 4 or 5 pixels, so single squares are hard to see, and clicking it does nothing.

## Not checked by hand

Most of 0.3.0 was checked by tests and offscreen pictures, not by playing. Not confirmed on the live screen: the wheel zoom, leaving by an exit, the three door styles, the four wall textures, the EXIT sign and its reflections in motion, the return question at the entrance, the Delete key, and a full card game started from a combat square. Quick-tap clicks were fixed for the likely cause ([chapter 034](making-of/0.3.0/034-quick-taps-and-the-entrance-boxes.md)) and await the owner's check. The announcer is for the owner's ear to judge.

## 0.3.1: not checked on screen

Most of 0.3.1 was checked by tests and by pictures rendered offscreen, not by playing. Not confirmed on the live screen:

- **The map editor redesign** (chapters [035](making-of/0.3.1/035-map-editor-palette-and-paint.md) to [039](making-of/0.3.1/039-map-editor-tutorial.md)): the palette, the six tools, walls, undo and redo, the inspector, the floor tabs and the tutorial. The keys (S, P, E, R, F, I, Cmd or Ctrl+Z and the rest) were not pressed, because the picture harness cannot press keys. The floor tab strip has not been seen with more floors than fit.
- **The Dudeburg intro**: its narration pace and scroll timing have not been heard in play ([chapter 002](making-of/0.3.1/002-dudeburg-intro.md)).
- **The Shovelchick Games wordmark** (chapter [034](making-of/0.3.1/034-white-intros-software-to-games.md)): the orange and the font were judged in frames only.
- **Zombie hands and the skeleton** (chapters [023](making-of/0.3.1/023-zombies-emerge.md) to [033](making-of/0.3.1/033-skeleton-climbs-hand-over-hand.md)): the sequences were not reviewed in a running game.
- **Dirt floors, rock ceilings and version 2 floors** in the first-person view, and the map editor opened from the converted `Floor01.json`.

## Seen only in captured frames

On 2026-12-07 the assistant looked at the signs, signposts, torches, the editor's colours and legend, the Design Mode corner and the CLOSE button, in frames captured from the running game on a scratch floor ([chapter 038](making-of/0.2.3/038-the-on-screen-pass.md)). The owner has not yet judged them by eye. Not tried at all: a real mouse wheel or trackpad on the floor list, and how the flicker looks in motion (only still frames were compared).

The doorways, the turned side-wall torches and the signs with their wood kept clear of the words ([chapter 039](making-of/0.2.3/039-real-doors.md)) have been seen only the same way.

Left as they are by the owner for now: in the editor, long legend labels are drawn smaller than short ones, one-way door arrows are small, and a torch on the same side as a sign is drawn over it.

## Dungeon

- **Several cell options do nothing in the crawler.** Hidden doors look and act like ordinary doors, and magic seals, pits, chutes, rotators, chests and special events can be placed and saved but have no effect. In the view a one-way door looks like a two-way one from both sides.
- **Dungeon fights are basic.** There is no fleeing, each fight starts with full life, and won squares fight again after leaving the dungeon or opening the map editor. Keys held are also forgotten, since nothing is saved.
- **Torchlight is approximate.** Each wall, floor and ceiling of a cell has one brightness, so the light changes in steps. A torch shows only on a side that is a wall.
- **A published game outside the source tree keeps its floors to itself**, in the `AppData/` folder it unpacked, which a later version does not refresh.
- **Floor files left in a build's `AppData/` are no longer read** when there is a source tree; the source's floors are.
- **Messages no longer reach a log.** The message log was removed with the dungeon screen's other panels (chapter [018](making-of/0.3.1/018-simpler-dungeon-crawler-screen.md)), so a sign's words show only on the sign. The owner should say whether the log is wanted back.
- **Coming back from the editor** makes a new dungeon screen on the same floor and square.
- The dungeon is a basic interface: the map is hidden (`showMap` in `DungeonCrawlerUI.json`) and there is no saving of where the party is.

## Carried over from TheLight

- **New Game plays the Dudeburg story, then opens TheLight's town.** The town, its people and the Zombies, Rats and Bats are *TheLight*'s, kept as placeholders. The only way into a match is a combat square in the dungeon.
- Count Vorhees, the player, has no voice or lines yet, so clicking his portrait on the board says nothing.
- Load Game and Settings buttons do nothing. There is no saving yet, so there is nothing to load.
- The six colour circles beside the player's counters stay dim: nothing lights them yet.
- The Charm and Relic card types have no rules; no card may use them. Exile and Mulligan are still open.
- Nobody has listened to the voices as they stand; they were set by reasoning and measurement, not by ear.
- *TheLight*'s list of town rendering that was never checked live still applies; see its `docs/KNOWN-ISSUES.md`.

## Repository and tests

- The README still shows *The Vampire and his Dog*'s two logos.
- One card-match test failed once on 2026-12-08 and passed on later runs ([chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).

## Deferred

- Comparing the announcer with a neural text-to-speech voice (Kokoro) is on the back burner.

## Platform

- *TheLight* was built and tested on macOS arm64. The project targets Windows too, but no Windows build has been made.
