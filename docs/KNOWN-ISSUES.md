<!-- 261206_code -->
<!-- 261211_documentation -->

# Dungine: Known issues

Last updated 2026-12-11, when Dungine 0.3.2 closed.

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

## 0.3.2: not checked on screen

Most of 0.3.2 was checked by tests and by pictures drawn off screen, not by playing. Not confirmed in the running game:

- **The torches**: the layered flames, the staggered flicker, the wall light and the warmer amber ([chapters 003](making-of/0.3.2/003-torch-flame.md), [008](making-of/0.3.2/008-torch-flicker.md) and [021](making-of/0.3.2/021-torch-light-and-rates-tuned.md)). Classic runs at 1 frame a second; whether that reads as fire is the owner's to judge.
- **The doors**: the oak and steel versions, the swing and its inward and outward options, the doors that stay open, and the open double door in a side wall ([chapters 004](making-of/0.3.2/004-wider-doors.md) to [015](making-of/0.3.2/015-open-door-leaf-order.md)). Only the oak and steel doors have been drawn; the six versions of each have not been compared side by side in play.
- **The overlays and the Options window**: the Map and Messages buttons, and the graphics slider and its three stops ([chapters 009](making-of/0.3.2/009-map-and-message-overlays.md), [012](making-of/0.3.2/012-options-window.md) and [014](making-of/0.3.2/014-graphics-style-slider.md)).
- **Smooth movement and the turn**, in Classic + and Modern ([chapter 011](making-of/0.3.2/011-smooth-movement.md)).
- **The intro's darker orange** ([chapter 016](making-of/0.3.2/016-darker-intro-orange.md)).
- **The code review** ([chapters 022](making-of/0.3.2/022-code-review-audio.md) to [030](making-of/0.3.2/030-code-review-tests.md)) was checked by the 466 tests and, for the audio, by matching sound fingerprints. The game was not launched after it, so a run through the title, town, dungeon, map editor and a card game is still owed.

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
- **The Messages overlay is a short list.** It names the events of a visit (a floor entered, a wall or locked door in the way, a key taken, a sign, a stair, a fight won or lost), and the words of a sign show on the sign as well. It is not a full log.
- **Coming back from the editor** makes a new dungeon screen on the same floor and square.
- The dungeon is a basic interface: the map is hidden at start (`showMap` in `DungeonCrawlerUI.json`; its overlay is one button away) and there is no saving of where the party is.
- **Doors do not close.** A door that has swung open stays open for the visit to its floor, and is shut again when the screen is made anew (a new game, or coming back from the map editor). Open doors are not saved.

## Carried over from TheLight

- **New Game plays the Dudeburg story, then opens TheLight's town.** The town, its people and the Zombies, Rats and Bats are *TheLight*'s, kept as placeholders. The only way into a match is a combat square in the dungeon.
- Count Vorhees, the player, has no voice or lines yet, so clicking his portrait on the board says nothing.
- Load Game and Settings buttons do nothing. There is no saving yet, so there is nothing to load.
- The six colour circles beside the player's counters stay dim: nothing lights them yet.
- The Charm and Relic card types have no rules; no card may use them. Exile and Mulligan are still open.
- Nobody has listened to the voices as they stand; they were set by reasoning and measurement, not by ear.
- *TheLight*'s list of town rendering that was never checked live still applies; see its `docs/KNOWN-ISSUES.md`.

## Repository and tests

- One card-match test failed once on 2026-12-08 and passed on later runs ([chapter 032](making-of/0.3.0/032-components-glow-and-the-entrance-sign.md)).

## Deferred

- Comparing the announcer with a neural text-to-speech voice (Kokoro) is on the back burner.

## Platform

- *TheLight* was built and tested on macOS arm64. The project targets Windows too, but no Windows build has been made.
