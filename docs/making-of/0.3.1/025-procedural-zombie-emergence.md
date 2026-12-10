<!-- 261209_code -->
<!-- 261209_documentation -->

# 025 · Zombies push through the dirt

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon encounters

## The goal

Make the soil move as zombies dig their way up, and vary the entrance from fight to fight.

## What we did

Each encounter generates three to five hands with spaced positions, different depths and sizes, and staggered start times. An opening widens around each hand as it rises. Dirt moves outward and settles in low banks that remain until the card battle opens.

## Decisions and trade-offs

The layout is generated once per encounter. The animation reuses the hand sprite and draws the dirt in code. The sequence lasts 1.9 seconds so even the last hand has time to clear the ground.

## Verification

The solution built without warnings. A check of 256 seeded layouts verified hand count, spacing, stagger, drawing order and completion before combat. Forty-seven focused test methods passed in-process. The animation was not visually reviewed in the running game.
