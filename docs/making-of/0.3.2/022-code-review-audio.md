<!-- 261211_code -->
<!-- 261211_documentation -->

# 022: Code review, part 1: Audio

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, audio

## The goal

The owner asked for a review of all of the code against the review checklist: DRY, focused classes and methods, .NET 11 and C# practice, MonoGame practice, performance, detailed names, formatting, missing tests, complete and accurate XML documentation, and no unused code. The review goes area by area, one slice at a time, and nothing it changes may change how the game looks, sounds or plays. This first slice is `src/Audio/`.

## What we did

- `BabbleVoicePlayer` is renamed `VoiceLinePlayer` (file and class), because it plays formant speech as well as babble. `GameBoardScene` follows the name.
- `FormantSynthesizer.SampleCount` and `Render` counted a line's samples with the same loop; both now call one `TotalSamples`.
- `Lexicon.Empty` was not used anywhere and is removed.
- The XML documentation is brought up to date:
  - The announcer's file is `Game/Audio/Voice/CheatCode.json`, not `Game/Announcer.json` (in `AnnouncerScore.cs`, `ModeAnnouncer.cs` and `StudioLogoAnnouncements` in `src/Data/Settings.cs`).
  - `Lexicon` no longer names a `Game/Pronunciations.json` that does not exist; it points at the files `PronunciationSettings.Load` reads.
  - `VoiceSettings.SampleRate` is the rate of all speech, not only babble.
  - The private methods of `AnnouncerSynthesizer` (`AddSpeech`, `IsVoiced`, `Render`, `Samples`, `Styled`, `Speak`, `Finish`, `Normalise`, `Muffle`, `Slap`, `Echo`) and its `Shape` record now have full XML documentation instead of plain comments, and its summary mentions the intro's narration.
- A new test, `VoiceFilesAreJoinedOnlyWhenTheyAgree`, checks that the three voice files are joined, and that a file whose shared settings differ from the first, or that repeats a voice, is refused with its name in the message.

## Decisions and trade-offs

- **Decision:** `FormantSynthesizer.Mix` is the same idea as `float.Lerp`, but it is kept: the two round differently in the last bit, so swapping them would change the samples very slightly. A review that must not change the sound leaves it.
- **Decision:** before the changes, a throwaway test recorded a fingerprint of every voice saying a test line, the narration path and every announcer line in every style. After the changes the fingerprints were identical, so the sound has not changed by a single sample. The throwaway test was then deleted.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 454 of 454 (451 before, plus the three cases of the new test) on 2026-12-11. The audio fingerprints before and after match exactly. The game was not launched, because nothing on screen or in the sound changed.

## What's next

The next slice of the review, `src/Data/`, when the owner has checked this one.
