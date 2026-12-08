<!-- 261207_code -->
<!-- 261207_documentation -->

# 018: An arena announcer style

- **Date:** 2026-12-07
- **Status:** Done (faster pace not yet judged by ear)
- **Area:** Speech engine, startup screens

## The goal

The owner asked for the announcer of [chapter 017](017-one-announcer-voice.md) to sound like the announcer of a 1990s fighting game.

## What we did

- The announcer now has styles in `Game/Announcer.json`. The words stay as written; a style sets the pitch, throat size, pace, pauses, the punch on each word, the gravel, the drive, an arcade loudspeaker and the arena's echo.
- `Arena`, now chosen, is deeper, slower and growling, with a wall slap and a longer hall.
- `Classic` is the voice of chapter 017. Set `"style": "Classic"` to bring it back; it renders the same samples as before.
- After listening, the owner asked for it a little faster: `stretch` went from 1.3 to 1.05 and `wordPauseMilliseconds` from 90 to 55, which says each line about a fifth quicker.

## Decisions and trade-offs

- **The genre, not a copy.** The style is made from numbers alone, with no recording from any game, and does not try to imitate a particular performer.
- **Styles over a second set of words.** One set of sounds serves every style, so a fix to a word reaches them all.

## Verification

- `dotnet test`: all 327 tests passed.
- The `Classic` debug line was compared byte for byte with the one rendered before this change. The owner heard the `Arena` style and asked for it faster; the faster pace has not been judged yet.

## What's next

The owner listens to the faster pace.
