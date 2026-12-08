<!-- 261208_code -->
<!-- 261208_documentation -->

# 039: Closing 0.3.0

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** docs

## The goal

The owner is ending the 0.3.0 iteration and asked for the version to be confirmed and the documents brought up to date.

## What we did

- Confirmed 0.3.0 (0.3.0.0) in `src/Dungine.csproj`, `src/app.manifest`, `src/ProjectInfo.cs`, `Game/Game.json` (window title), `TitleScreen.json` (title screen) and its test. Nothing needed changing.
- Updated the README, manual, changelog, known issues, release notes and the making-of indexes. Several statements had gone stale, such as the manual's old title screen and "no floors are shipped".
- Suggested seven changes to the agent instruction files, which the owner approved: the full list of files that carry the version, how the logo screen is skipped, Mac Quit, a repeated line, the closing date, the build and test commands, and the empty lore folder.
- Brought the notices, FAQ, roadmap and troubleshooting pages up to date, at the owner's request.

## What carries forward

- Floor data stores wall variants and door styles on the shared edge of two squares.
- Rules that can be tested without a screen (`EditorTool`, `FloorEdits`, `MapEditorView`, `DungeonCombat`) live apart from drawing.
- Offscreen pictures catch layout faults but not feel: input, motion and sound still need the owner.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 366 tests. The game was not played and nothing was published.

## Pictures and attachments

None.

## What's next

The owner commits, and decides what the next iteration holds.
