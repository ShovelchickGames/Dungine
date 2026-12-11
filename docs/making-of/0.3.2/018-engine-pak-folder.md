<!-- 261211_code -->
<!-- 261211_documentation -->

# 018: AppData becomes Engine.pak

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** tooling, content, docs

## The goal

Dungine is becoming an engine. The genre resources belong in a top-level folder of their own, `Engine.pak/`, and each game is laid over it as a `<GameName>.cart` folder (the first is `NonameWorld.cart/`). The owner asked to move `src/AppData` there, and to keep running and publishing unchanged.

## What we did

`git mv src/AppData Engine.pak`, so history follows. `src/Dungine.csproj` now copies `../Engine.pak/**` beside a build as `AppData/` (a `Link`), and the publish step stages `../Engine.pak`, runs `tools/PakImages` on it with `Engine.pak/Game/Pak.json`, and zips it into `AppData.pak` as before. The game still unpacks `AppData.pak` to `AppData/` beside the executable, so `AppDataFolder` and the tests that read `AppData` beside the test binaries needed no change. `GameData.FindSourceRoot` now looks for `Engine.pak` beside the project folder, so the editor still saves floors to the source. `.gitignore`, the READMEs, the FAQ, the troubleshooting and manual pages and the series conventions name the new folder.

## Decisions and trade-offs

- **Decision:** the run-time folder and the pack keep the names `AppData` and `AppData.pak`, so a published game, an unpacked folder and the tests see no difference. Only the source folder is renamed. Rejected: renaming the pack too, which would make every already-unpacked game look broken.
- Cart support (a `.cart` folder overriding engine files) is not built; this only makes room for it.

## Verification

`dotnet build src/Dungine.slnx` had 0 errors and 0 warnings. The test suite fails the same 190 tests before and after the move (451 in all); none is new. Publishing runs as far as `tools/PakImages`, which stops because `Engine.pak/Game/Pak.json` names `Actor/Everwoven/*/*-FrontView.png`, which the reorganisation moved; so I did not see `AppData.pak` made, or the game run.

## What's next

Fix the paths the reorganisation left behind (`Pak.json`, `Pronunciations.json`, the actor files), then publish once to check the pack.
