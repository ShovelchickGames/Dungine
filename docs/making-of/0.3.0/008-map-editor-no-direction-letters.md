<!-- 261207_code -->
<!-- 261207_documentation -->

# 008: Map editor without direction letters

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, options panel

## The goal

The owner asked to remove the letters (N, E, S, W) on the door components, since the tick boxes are enough.

## What we did

- The compass tick boxes of doors and the light source no longer have letters; their places around the icon show the direction.
- A tick box without a label is centred in its slot, so the north and south boxes sit over and under the icon.
- Each slot is now as wide as a line is high (or narrower if the panel is), since no letter needs room.
- The unused `north`, `east`, `south` and `west` words of `text.panel` and `SideOf` are gone. The `text.info` words stay, for the cell information.

## Assumptions

- The letters appeared only on doors and the light source, so nothing else changed.

## Verification

`dotnet build` and `dotnet test`: 0 warnings, 314 tests pass.
