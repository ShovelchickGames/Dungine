<!-- 261211_code -->
<!-- 261211_documentation -->

# 030: Code review, part 9: the tests

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, tests

## The goal

The last part of the review (after [chapter 029](029-code-review-startup-and-root-files.md)) covers `tests/Dungine.Tests`: 46 files and 466 tests. The tests must test the same things, and all must still pass.

## What we did

- **One place says where the shipped AppData is.** 44 places in 25 files wrote out `Path.Combine(AppContext.BaseDirectory, "AppData")`, and 12 classes kept their own copy of it in a field. The new `TestAppData.Root` holds it, and those fields are gone.
- **Tests find settings files by the code's own names.** 56 file paths written out in the tests, such as `"Genre/CardBattle/GameBoard/GameBoard.json"`, are now the constant the game itself loads them by, such as `BoardSettings.File`. A file that moves then needs one change, not one in the code and several in the tests. `MapEditorScene.SettingsFile` becomes `internal` for this, as `DungeonScene.SettingsFile` already is. `InputAndMessageFilesLoadFromTheirNamedPaths` (chapter 029) still pins two of the paths, so a constant that drifts from the shipped files is caught.
- **Every test has its XML documentation.** The 28 test methods without a summary, which the compiler's documentation check reported, now have one: in `BoardPartsTests`, `ColorCircleTests`, `DungeonMotionTests`, `DungeonOptionsTests`, `DungeonTests`, `FloorFormatTests`, `MapEditorTests` and `MatchTests`.
- **No unused code was found.** Every private helper in the tests is used.

## Decisions and trade-offs

- **Decision:** paths in `[InlineData]` and in documentation comments stay written out: those are the test's data or its description, not a file it loads.
- **Open:** with this part, a build with `GenerateDocumentationFile` on gives no warnings in `src/` or `tests/`. Turning it on in the project files would make the compiler check the documentation on every build; that is the owner's decision.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 466 of 466 on 2026-12-11. A build with `GenerateDocumentationFile` on gives no warnings. The game was not launched: only the tests and one constant's visibility changed.

## What's next

This finishes the code review that began with [chapter 022](022-code-review-audio.md).
