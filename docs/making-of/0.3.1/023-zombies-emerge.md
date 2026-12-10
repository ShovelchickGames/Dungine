<!-- 261209_code -->
<!-- 261209_documentation -->

# 023 · Zombies emerge from the dirt

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon encounters

## The goal

Give Zombies a first-person entrance before their card battle.

## What we did

The camera looks down into the square the party just entered. Two hands rise at different times and scatter dirt before the card board opens. Movement pauses during the 1.65-second sequence.

## Decisions and trade-offs

The dungeon resolves the opponent before starting the animation. A Random square shows the same entrance when it rolls Zombies, and the same resolved opponent continues into the battle.

## Verification

The solution built without warnings. The focused in-process checks covered encounter selection and dungeon behavior. The animation was not reviewed in a running game.
