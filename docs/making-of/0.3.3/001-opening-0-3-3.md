<!-- 261211_code -->
<!-- 261211_documentation -->

# 001: Opening 0.3.3

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** project, docs

## The goal

0.3.2 closed on 2026-12-11 (its [making-of](../0.3.2/README.md) runs to chapter 031, and its [release notes](../../rn/rn0.3.2.md) are final), and the next iteration opens as 0.3.3.

## What we did

The version is 0.3.3.0 in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. The title screen reads "Dungine v0.3.3" and the title bar "Dungine 0.3.3", from `titleText` and `windowTitle` in `NonameWorld.cart/Game/Game.json`, with the test that expects the title text. The conventions, `CLAUDE.md`, README, manual, FAQ, changelog and release notes follow, and this folder was started.

## Decisions and trade-offs

- **Decision:** the known issues and roadmap are unchanged, because what 0.3.2 left open, such as the look and motion checked only in pictures, is still open.

## Pictures and attachments

None.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 466 tests. The game was not launched, so the title screen was not checked by eye.

## What's next

The owner commits, and gives the first item of 0.3.3.
