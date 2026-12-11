<!-- 261211_code -->
<!-- 261211_documentation -->

# 017: Voices split by speaker

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** content, audio

## The goal

`Voices.json` held every voice in one file. The owner asked for one file for each kind of speaker.

## What we did

`src/AppData/Game/Audio/Voice/Voices.json` became three files in the same folder: `Dudeburg-Voice.json` (DudeburgNarrator), `EverwovenVoice.json` (LadyLight) and `MobVoice.json` (Zombie, Rat and Bat). `VoiceSettings.Load` in `src/Audio/VoiceProfile.cs` reads all three and joins their voices; the intro and the game board use it. `Voices.json` is gone.

## Decisions and trade-offs

- **Decision:** each file carries `sampleRate`, `volume` and `captionLingerSeconds`, and loading fails if they differ, rather than one file owning them. A voice name in two files also fails. The voices themselves are unchanged.

## Verification

`dotnet build src/Dungine.slnx` had 0 errors. The voice tests that only need these files pass. The suite still has failures (185 of 451, 188 before this change) because the reorganisation left other paths behind, such as `Game/Pronunciations.json` and the actor files. I did not hear the game: its data is mid-move, so the intro could not be listened to.

## What's next

Point the remaining stale voice paths (`Pronunciations.json`, `Announcer.json`) at their new folders once the reorganisation settles.
