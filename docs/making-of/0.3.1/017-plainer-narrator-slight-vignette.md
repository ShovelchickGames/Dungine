<!-- 261208_code -->
<!-- 261208_documentation -->

# 017 · A plainer narrator and a slight vignette

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio and presentation

## The goal

The owner asked for the narrator to be retuned around the synthesizer's most natural pronunciations, with no need to sound like Attenborough, and for a slight vignette on the watercolors.

## What we did

[Chapter 016](016-dudeburg-fog-vignette-narration.md) had already restored the spoken R sounds and familiar vowels. On top of that:

- The documentary tuning of [chapter 007](007-dudeburg-documentary-read.md) is gone: the pitch moves less, pauses are shorter and the voice is a little less deep.
- Two-part vowels, as in “day”, “night” and “now”, were said as two full vowels. The second is now a short slide from the first.
- Consonants were nearly silent, so their gain went from 0.045 to 0.12.
- The vignette's opacity went from 0.76 to 0.35.

## Decisions and trade-offs

- **Decision:** the consonant gain stays well below the mode announcer's, because static was a complaint before ([chapter 003](003-dudeburg-narrator.md)).

## Verification

The solution built with zero warnings and errors and all 369 tests passed. The east painting was drawn offscreen and showed a light darkening at its edges. The two sections rendered to 49.66 and 50.84 seconds. Nobody has judged the voice by ear.

## What's next

The owner listens and looks.
