<!-- 261208_code -->
<!-- 261208_documentation -->

# 002 · The Dudeburg intro

- **Date** 2026-12-08
- **Status** Done
- **Area** Story, audio and presentation

## The goal

Give players a reason to visit Dudeburg and wonder what is rising from its old well.

## What we did

New Game opens with the story in `Narrator.md`. The first part scrolls up the left column and the second follows on the right. The town opens after the narration, and a skip control lets players enter it early.

## Decisions and trade-offs

The existing formant synthesizer reads the same text the player sees. Dudeburg has its own lower-pitched, measured voice with pauses at the ends of sentences. The game dictionary supplies pronunciations for Dudeburg and Cravenwest. The length of the synthesized audio sets the scroll timing.

## Verification

The solution built with zero warnings and errors. A direct check rendered both chapters to non-silent PCM at 65.13 and 66.40 seconds. The test runner could not open its local socket in this session. In-game playback and the look of the scroll still need a playthrough.

## What's next

Listen to the introduction in the game to judge the delivery and see how comfortably the text reads at that pace.
