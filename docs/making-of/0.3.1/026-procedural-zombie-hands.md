<!-- 261209_code -->
<!-- 261209_documentation -->

# 026 · Hand shapes made in code

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon encounters

## The goal

Give each hand its own shape when zombies dig out of the dungeon floor.

## What we did

The game paints an individual sprite for each rising hand when an encounter starts. Finger lengths and bends, palm width, skin color, surface mottling, and sleeve folds vary. The scene uses those sprites throughout the emergence and releases them when combat opens.

## Decisions and trade-offs

The game now uses generated hands by default. An existing custom configuration can still specify a sprite through `combat.zombieHandTexture`.

## Verification

The solution built without warnings. Twenty seeds produced distinct transparent sprites, five were inspected visually, and 47 focused test methods passed in-process. The full animation was not reviewed in a running game.
