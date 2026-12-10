<!-- 261209_code -->
<!-- 261209_documentation -->

# 024 · Smooth rock overhead

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon rendering and map creation

## The goal

Give newly created dungeon floors a continuous smooth-rock ceiling with subtle variation.

## What we did

Four 512 × 512 textures share matching edges. The floor generator assigns one variant to each cell and saves those choices in the ceiling layer. The first-person renderer projects the rock with the same perspective and lighting as the other dungeon surfaces.

## Decisions and trade-offs

Existing maps keep the ceiling layer they already have. The renderer uses the flat ceiling color for legacy ceiling entries and maps without a ceiling layer.

## Verification

Every ordered pair matched pixel for pixel along both axes, and a mixed 4 × 4 preview was inspected. The solution built without warnings. The focused in-process checks included a blank floor and its ceiling layer round-tripping through disk and the editor. The textures were not reviewed in a running game.
