<!-- 261211_code -->
<!-- 261211_documentation -->

# 029: Code review, part 8: startup and the files at the root of src

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality

## The goal

After the scenes ([chapter 028](028-code-review-map-editor-scenes.md)), the review reaches `src/Startup/` and the files at the root of `src/`: `DungineGame`, `Program`, `ConfirmDialog`, `UiFont`, `RoundedShapes`, `WindowLimits`, `WindowShape`, `RarityIcon` and `BoardDiagnostics`. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **`DungineGame` says each window rule once.** Choosing between the free window (the town's) and the window in the board's shape was written out four times; `OpenPlayWindow` now makes that choice. The board's ratio is the `BoardRatio` property. The play window's smallest width, which was worked out in two places, is now `SmallestPlayWidth`. The input file's path is the new `InputSettings.File`, and three fully qualified names (`StringBuilder`, `ExceptionDispatchInfo`, `Viewport`) are shortened by `using` lines.
- **Diagnostics cost nothing when they are off.** The window's state line, written once a second, and the full screen line were built as strings even when `QOTD_DIAGNOSTICS` was not set. `BoardDiagnostics.IsOn` now lets the game skip them. `BoardDiagnostics` reads the variable once, under one name, instead of twice.
- **`ConfirmDialog` names the right file.** Its documentation and one of its errors said the questions are in `Game/Dialog.json`, a file that does not exist; they are in `Game/Messages.json`. Both errors now name `DialogSettings.File`, and three summaries in the scenes that named the old file are corrected.
- **`UiFont` fits a line to a width in one place.** `DrawCentred`, `DrawMiddle` and `DrawLeft` each shrank a line that was too wide; `FitWidth` does it for all three. `Wrap` joins a word to the line once instead of twice.
- **`RoundedShapes` keeps its three image caches with one set of helpers.** The dashed outlines, the colour rings and the arc bands each had the same code to reuse an image, free old ones when the cache is full and keep a new one. `Reuse`, `Keep` and `FreeAll` now do this, with the cache's size (8) and the time an image may go undrawn (3 seconds) as named constants.
- **`RarityIcon` looks up the glow colour once** per icon instead of once per pixel.
- **Every member has its XML documentation**: about 60 members, including the private parts of `UiFont`, the `RoundedShapes` image makers, the native calls in `WindowLimits` and `ShovelchickIntro.RoundCorner`.
- **One new test,** `InputAndMessageFilesLoadFromTheirNamedPaths` in `GameDataTests`, checks that `InputSettings.File` and `DialogSettings.File` name the shipped files and that both files load from there.

## Decisions and trade-offs

- **Decision:** the colour rings and arc bands stay found by a string key. Building that string on each draw costs a little. A key of numbers would avoid that, but the string rounds the sizes, so nearly equal rings share one image; a different key would change which images are shared.
- **Decision:** `ProjectInfo` stays. It holds the project's header and version, and the conventions file lists it among the places the version lives.
- **Decision:** `ShovelchickIntro` keeps its `ShovelchickGames.Startup` namespace, which marks it as the studio's code rather than this game's.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 466 of 466 on 2026-12-11. A build of `src/Dungine.csproj` with `GenerateDocumentationFile` on gives no warnings. The game was not launched: the window code makes the same choices in the same order, the caches keep the same images, and the only text that changed is in two error messages for a broken data file.

## What's next

The last slice, the tests.
