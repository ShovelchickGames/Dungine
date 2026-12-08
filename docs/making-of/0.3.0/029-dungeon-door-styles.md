<!-- 261208_code -->
<!-- 261208_documentation -->

# 029: Three dungeon door styles

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Map editor, dungeon rendering, art

## The goal

Let map makers choose a steel plate door or a rectangular oak door alongside the original arched door.

## What we did

Added both original sprites to `src/AppData/DungeonCrawler/Asset/` and gave the editor a preview of each style. Pick the visible two-way door tool, choose a style and tick the sides where it should be placed. With a square selected, choosing a style updates its existing visible two-way doors.

## Decisions and trade-offs

- A floor stores the style on the same map edge as the door. The original `d` still means an arched door, and `o` and `s` mean rectangular oak and steel plate. The new characters share the same movement and lock rules as the original two-way door.
- The first-person view fits the portrait sprites onto transparent square textures so the wall shows around the stone frames. Both front and side faces use the style saved on the edge.

## Verification

The solution built cleanly. The 345 xUnit tests passed in-process because the standard test host could not open a local socket. The door regression cases cover placement, style changes, floor JSON round trips, key locks and first-person face selection. Both imported PNGs match the originals byte for byte. The live game visuals were not checked.
