<!-- 261208_code -->
<!-- 261208_documentation -->

# 001: Opening 0.3.1

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** project, docs

## The goal

0.3.0 [closed](../0.3.0/039-closing-0-3-0.md), and the next iteration opens as 0.3.1.

## What we did

The version is 0.3.1.0 in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. The title screen reads "Dungine v0.3.1" (with the test that expects it) and the title bar "Dungine 0.3.1". The conventions, `CLAUDE.md`, README, manual, FAQ, changelog and release notes follow, and this folder was started.

## Decisions and trade-offs

- **Decision:** 0.3.1 started in the shared [0.3 release notes](../../rn/rn0.3.0.md); at closing they were split into one file per version ([chapter 040](040-closing-0-3-1.md)).
- **Decision:** the known issues and roadmap are unchanged, because what 0.3.0 left open is still open.

## Pictures and attachments

None.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 366 tests. The game was launched for the owner to check the title screen; it was not checked by eye here.

## What's next

The owner commits, and gives the first item of 0.3.1.
