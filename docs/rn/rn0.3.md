<!-- 261207_code -->
<!-- 261208_documentation -->

# Dungine: Version 0.3 release notes

The story is in the making-of ([0.3.1](../making-of/0.3.1/README.md), [0.3.0](../making-of/0.3.0/README.md), and [0.2.3](../making-of/0.2.3/README.md) for the work before it); the list of changes is in the [changelog](../CHANGELOG.md).

## Version 0.3.1.0 (in progress)

Opened on 2026-12-08. The title screen reads "Dungine v0.3.1" and the title bar "Dungine 0.3.1".

## Version 0.3.0.0 (2026-12-08)

The project and the game are now named Dungine, and iterations go by version number. The title screen reads "Dungine v0.3.0" and the title bar "Dungine 0.3.0".

### The dungeon

- Floors up to 32×32, numbered 1 to 99.
- An entrance (IN) and exits (OUT), with a swinging, lit EXIT sign.
- Combat squares open the card game, then return you to the dungeon.
- Keys that open their own doors, and paired teleporters.
- Arched, oak and steel doors, four stone wall textures, and doorways that look like doors.
- Walls block torchlight, and Darkness squares show only what torches light.

### The map editor

- A fixed 1440×920 window with wheel zoom down to 8×8, right-drag to move, and a mini-map.
- Pick a square first or an option first, paint darkness by dragging, and clear a square with Delete.
- A COMPONENTS panel, a rotating glow on the selection, and an insert-a-floor box that asks where and how big.
- Unsaved edits are kept for every floor, and one SAVE writes them all, to `src/AppData/` when run from the source tree.

### Elsewhere

- An arena-style announcer, made by code, calls out debug and design modes, which are now switched on from the startup screens.
- Clicking the ponytail goes on to "Powered by Dungine".
- Quit from the Mac menu exits without asking, and quick clicks are no longer lost.

### Removed

Elevators, the ten old floors and the lore documents.

### For developers

Build with `dotnet build src/Dungine.slnx`; the solution moved into `src/`. Agent instructions are in `.github/agents/`. See [Known issues](../KNOWN-ISSUES.md) before relying on anything: much of this version has not been checked by hand.
