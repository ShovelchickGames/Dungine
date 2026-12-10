<!-- 261209_code -->
<!-- 261209_documentation -->

# 027 · Zombies crawl and reach

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon encounters

## The goal

Show zombies pulling themselves out of the dirt and reaching for the party before combat.

## What we did

Three or four zombies rise at staggered times. They brace against the ground, pull up to the waist, and reach toward the party with one arm leading. The dirt still opens and piles up around each zombie. The card battle opens after 2.65 seconds.

## Decisions and trade-offs

The animation uses three illustrated torsos and procedurally painted arms. The game chooses the placement, timing, height, and leading arm for each zombie.

## Verification

The solution built without warnings, and the torso sprites were inspected and copied into the build output. The full sequence was not reviewed in a running game.
