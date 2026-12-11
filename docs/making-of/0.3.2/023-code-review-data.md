<!-- 261211_code -->
<!-- 261211_documentation -->

# 023: Code review, part 2: Data

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, data loading

## The goal

The second slice of the code review (see [chapter 022](022-code-review-audio.md)) covers `src/Data/`: the loader of the AppData files, the shapes of those files, the player's preferences and the unpacking of a published game's data. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **One file of 2,186 lines becomes nine.** `Settings.cs` held all 116 shapes of the JSON files. They now sit in files by area: `GameSettings.cs` (window, input, fonts, button areas, the flow of screens), `DialogSettings.cs`, `IntroSettings.cs` (the studio screens, the title screen and the placeholder), `DungeonSettings.cs`, `MapEditorSettings.cs`, `TownSettings.cs`, `BoardSettings.cs` (the match, the characters and the board), `SpellEffectSettings.cs` and `CardFrameSettings.cs` (frames, rarities and the card library). The types themselves were moved, not changed: a script checked that the nine files hold exactly the text of the old one.
- **Each well-used data file names its path once.** `GameSettings.File`, `DialogSettings.File`, `StudioLogoSettings.File`, `BoardSettings.File`, `MatchSettings.File`, `RaritySettings.File`, `LibrarySettings.File` and `KeywordSettings.File` replace 21 copies of the same path strings in the code. The tests keep writing the paths out, so they still check where the files are.
- **`GameData` repeats itself less.** The three walks over the set folders share `SetFolders`, the two reads of the card colours share `LoadCardColors`, and the two copies of a texture's pixels share `PixelsOf`. Its fields are together at the top, and its private helpers have XML documentation.
- **Two settings that did nothing are gone.** `textDropFraction` (the card frame's cost disc; its own documentation said it was not used) is removed from the code and from `Engine.pak/Genre/CardBattle/Card/Frames.json`, and the town's `squirrels`, a legacy setting no file uses, is removed from the code.
- **The documentation says where the files really are.** About twenty summaries named paths from before the `Engine.pak` and cart layout, such as `Game/Dialog.json` (now `Game/Messages.json`), `AppData/Match.json` and `AppData/Game/Town/Town.json`. They now name `Game/Messages.json`, `Genre/CardBattle/Match.json`, `World/Dudeburg/Town.json` and so on. Missing `<param>` and `<returns>` tags are added, and `PlayerPreferences`'s private members are documented.
- **New tests.** `ColoursAreReadOnlyAsHashAndSixHexDigits` checks that a colour is read only as `#RRGGBB` and that a bad one names its file and line, and `WrittenFilesReplaceTheOldOneAndLeaveNothingBehind` checks that `GameData.WriteText` replaces a file whole, makes its folder and leaves no temporary file.
- `.github/agents/Dungine-Series-Conventions.md` now points at `src/Data/BoardSettings.cs` for `ShardColorCircles`.

## Decisions and trade-offs

- **Decision:** the split follows the game's areas, so a change to one screen's settings touches one file. `BoardSettings.cs` is still the largest (the board has many styles), but everything in it is the board's.
- **Decision:** six more settings are read from the data but used by no code: `doorIronColor` and `doorFrameColor` in `DungeonCrawlerUI.json`, and `paintOptions`, `art.twoWayLength`, `art.arrowheadHalfWidth` and `text.info.notes` in `DungeonCrawlerMapEditor.json`. They are left in place for the owner to decide, because `Engine.pak/README.md` still describes some of them as working.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 460 of 460 (454 before, plus the six cases of the two new tests) on 2026-12-11. The shipped data still loads, as the tests that read every shipped file show. The game was not launched, because nothing on screen changed.

## What's next

The owner's decision on the six unused settings, then the next slice, `src/Rules/`.
