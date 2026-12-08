<!-- 261208_code -->
<!-- 261208_documentation -->

# 007 · A documentary reading of the whole story

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio

## The goal

The owner asked for another pass over the entire narration, tighter and as natural as possible, in the manner of Sir David Attenborough's documentaries.

## What we did

We printed the sounds of every word in both sections. Many were still sounded out by spelling, and small words such as “has”, “from” and “some” were stressed as heavily as the words that matter. `Game/Intro/Pronunciations.json` now gives the narrator British pronunciations and light small words. In `Game/Voices.json` the words run together, the pauses between sentences are longer, and the pitch is a little lower with more rise and fall. The story's text is unchanged.

## Decisions and trade-offs

- **Decision:** the narrator's new words have their own file, so the card game's voices keep their pronunciations.
- **Decision:** this is a style of delivery made by the game's synthesizer. It does not copy or sample anyone's voice, and a formant voice will not pass for a person.
- **Decision:** no breath noise, because it was removed earlier as static ([chapter 003](003-dudeburg-narrator.md)).

## Verification

The solution built with zero warnings and errors and all 367 tests passed. Both sections were rendered to audio with the intro's own code: they now run 49.20 and 51.41 seconds, down from 51.41 and 54.87. Nobody has judged the sound by ear yet.

## What's next

The owner listens.
