<!-- 261208_code -->
<!-- 261208_documentation -->

# 031: The swinging EXIT sign

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Dungeon rendering and lighting

## The goal

Make the way out easy to spot from the first-person dungeon view.

## What we did

A short red cylinder hangs by a chain from the ceiling above every OUT square. White EXIT lettering repeats around the curved surface. The chain and cylinder swing together from a fixed ceiling mount.

## Decisions and trade-offs

The exit sign casts steady red light that fades to zero two cells away. The dungeon traces the light through open edges, so a wall can catch the light on one side and leave the other side dark. The lettering, colours, radius and swing timing are set in `DungeonCrawlerUI.json`.

## Verification

The solution built cleanly and all 356 xUnit tests passed in-process. The exit tests cover the light's range and wall occlusion, the swing and the order in which nearer walls cover the sign. The graphics smoke test could not create an OpenGL device in this environment, so the live visuals remain unverified.
