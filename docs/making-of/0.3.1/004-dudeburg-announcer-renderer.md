<!-- 261208_code -->
<!-- 261208_documentation -->

# 004 · Dudeburg uses the mode announcer renderer

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio

## The goal

Use the speech renderer behind “Debug mode enabled” for the Dudeburg intro.

## What we did

The mode announcer uses a score written sound by sound. The intro builds its score from the script and the game's pronunciation dictionary, then sends it through the same vocal tract. The narrator uses a measured documentary delivery, with short clause pauses, no added breath and a low-pass filter to soften the voice. The existing mode announcements still use their authored scores and arena style.

## Verification

The solution built with zero warnings and errors. Both chapters and all configured mode announcements produced non-silent audio. The new renderer still measured more relative high-frequency energy than the prior engine in an automated comparison. That measure includes speech harmonics and cannot establish whether static is audible. The mix and voice resemblance still need an in-game listening check.
