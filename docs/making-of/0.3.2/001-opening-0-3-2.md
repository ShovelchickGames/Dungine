<!-- 261211_code -->
<!-- 261211_documentation -->

# 001: Opening 0.3.2

- **Date:** 2026-12-11
- **Status:** In progress
- **Area:** project, docs

## The goal

0.3.1 [closed](../0.3.1/040-closing-0-3-1.md) on 2026-12-11, and the next iteration opens as 0.3.2.

## What we did

The version is 0.3.2.0 in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. The title screen reads "Dungine v0.3.2" (with the test that expects it) and the title bar "Dungine 0.3.2". The conventions, `CLAUDE.md`, README, manual, FAQ, changelog and release notes follow, and this folder was started.

## Decisions and trade-offs

- **Decision:** the known issues and roadmap are unchanged, because what 0.3.1 left open is still open.

## Pictures and attachments

None.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests. The game was not launched, so the title screen was not checked by eye.

## What's next

The owner commits, and gives the first item of 0.3.2.
