<!-- 261207_code -->
<!-- 261207_documentation -->

# 016: Spoken mode announcements

- **Date:** 2026-12-07
- **Status:** Done (voice character unverified by ear)
- **Area:** Startup screens, speech engine

## The goal

The owner asked that switching on debug mode say "DEBUG MODE ENABLED" like the Mortal Kombat announcer, and design mode say "DESIGN MODE ENABLED" like the Street Fighter II announcer.

## What we did

- Two formant voices in `Game/Voices.json`: `AnnouncerDebug` (very deep, 68 Hz, big throat, slow and drawn out, hoarse) and `AnnouncerDesign` (mid pitch, 150 Hz, quick, strong stress). The speech is made by the game's own formant engine; no recording or game audio is used.
- The lines and voice names are `announcements` in `Game/StudioLogo/StudioLogo.json`. `debug`, `mode`, `enabled` and `design` are spelt out in `Game/Pronunciations.json`.
- `ModeAnnouncer` (in `src/Audio`) is owned by `GameData`, so the line is not cut off when the startup screen is left.
- `GameData.EnableDebugMode()` and `EnableDesignMode()` return true only when the mode was off, so the line is said once and not again when the hotspot is clicked again.
- Tests: the once-only rule, and the shipped voices exist, render sound, and the debug one is lower and slower.

## Assumptions

- **The voices have not been heard.** Tune by ear with `basePitchHertz`, `syllableSeconds`, `wordGapSeconds`, `formantScale` (lower is deeper), `accent`, `declination` and `jitter` (higher is more gravelly).
- A new announcement cuts off one still sounding.
