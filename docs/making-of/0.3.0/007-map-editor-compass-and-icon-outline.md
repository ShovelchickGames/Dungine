<!-- 261207_code -->
<!-- 261207_documentation -->

# 007: Map editor compass doors, one-line hazards and icon outlines

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, options panel

## The goal

The owner asked for doors laid out as a compass (N above the icon, W left, E right, S below), no tick box for the inaccessible icon, pit, chute and both rotators on one line, and a 1-pixel black outline on the icons.

## What we did

- The four kinds of door and the light source are compass blocks, three lines high. `compassPerRow` in `DungeonCrawlerMapEditor.json` sets how many stand side by side (2), which keeps the panel about as tall as before (20 lines).
- The inaccessible icon is clicked on and off, like the others.
- Pit, chute, rotate CW and rotate CCW share one line.
- Every icon has a 1-pixel outline (`iconOutlineColor`, black), drawn last so the gold selected outline and the hover outline stay visible inside it. Icons are centred in their slot.

## Assumptions

- The compass layout applies to all N/E/S/W components: the four doors and the light source.
- Two compass blocks per line (the setting can be 1 to 3).
- Each box keeps its letter beside it.

## Verification

Built with no warnings and all 314 tests passed (macOS); the options test checks the compass geometry of all five blocks, the shared line and that inaccessible has no tick box. The editor window was not checked by eye.
