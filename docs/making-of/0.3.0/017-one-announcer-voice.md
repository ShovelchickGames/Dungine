<!-- 261207_code -->
<!-- 261207_documentation -->

# 017: One announcer voice

- **Date:** 2026-12-07
- **Status:** Done (not yet judged by ear)
- **Area:** Speech engine, startup screens

## The goal

The two announcements of [chapter 016](016-mode-announcer-voices.md) did not sound realistic. The owner asked for the formant speech to be made as good as it can be, with one announcer, before trying a neural voice (Kokoro).

## What we did

- A second synthesizer for fixed lines, `src/Audio/AnnouncerSynthesizer.cs`. Its voice passes through the formant filters one after another, as through a throat, with a nasal filter for "m" and "n", separate hiss for bursts and "z", a push as through loud speakers, and a hall echo.
- Every sound of the two lines is written out in `Game/Announcer.json`, with its length, formants and pitch, so that diphthongs glide and each "b", "d" and "g" closes and bursts. "Mode enabled" is the same in both lines.
- `ModeAnnouncer` makes each line when it is first said and keeps it.
- The two announcer voices of `Game/Voices.json` and their four dictionary words are removed.

## Decisions and trade-offs

- **Hand-written sounds, not spelling rules.** The general engine has to say any text, so it guesses each sound. The announcer says two lines, so every sound can be tuned. A new line means writing out its words.
- **A separate synthesizer.** Changing the general engine's filters would also have changed the zombie and Lady Light.

## Verification

- `dotnet test`: all 326 tests passed.
- A spectrogram of both lines showed distinct formants, glides and bursts. The sound has not been judged by ear.

## What's next

The owner listens. Then Kokoro is tried for comparison. Playing its recordings would change the rule that speech is made by code, never recorded.
