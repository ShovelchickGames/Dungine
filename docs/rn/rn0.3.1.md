<!-- 261211_code -->
<!-- 261211_documentation -->

# Dungine: Version 0.3.1 release notes

The story is in the making-of ([0.3.1](../making-of/0.3.1/README.md), and [0.3.0](../making-of/0.3.0/README.md) for the iteration before it); the list of changes is in the [changelog](../CHANGELOG.md). The previous version's notes are in [0.3.0](rn0.3.0.md).

## Version 0.3.1.0 (closed 2026-12-11)

Opened on 2026-12-08 and closed on 2026-12-11. The title screen reads "Dungine v0.3.1" and the title bar "Dungine 0.3.1".

### The story

- New Game plays a narrated story of Dudeburg in two scrolling parts, then opens the town. Players can skip it.
- The Shovelchick Games intro sits on white, and "Software" turns into "Games" in orange.

### The dungeon

- The dungeon screen is only the view now, filling the window's height on the right. Portraits, compass and message log are gone.
- New floors are filled with dirt, and their ceilings are rock.
- Zombie hands rise from the dirt before a combat, and a skeleton climbs out before a fight with Skeletons or Skeleton Warriors.
- Floors are saved in a format that can grow: a registry of tiles and objects, with floors, ceilings and walls set cell by cell. Old floor files are converted when read.

### The map editor

- A palette of FLOOR, CEILING, WALLS and OBJECTS tabs, with tools to select, paint, erase, draw rectangles, fill and pick a tile.
- Walls and doors are painted on the side of a square nearest the pointer, and a room can be drawn in one drag.
- Undo and redo, with Cmd or Ctrl+Z.
- An inspector on the right lists the objects on a square and edits them.
- A numbered tab for each floor.
- A 24-page tutorial, offered the first time the editor opens and brought back by its HELP button.

### For developers

Build with `dotnet build src/Dungine.slnx`, and test with `dotnet test src/Dungine.slnx`, which ran 423 tests on 2026-12-11. Agent instructions are in `.github/agents/`. See [Known issues](../KNOWN-ISSUES.md) before relying on anything: most of this version has been checked in pictures, not by playing.
