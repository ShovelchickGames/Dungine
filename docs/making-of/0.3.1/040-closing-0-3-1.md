<!-- 261211_code -->
<!-- 261211_documentation -->

# 040: Closing 0.3.1

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** docs

## The goal

The owner is ending the 0.3.1 iteration and asked for the version to be confirmed, the agent files reviewed, and the documents brought up to date.

## What we did

- Confirmed 0.3.1.0 in `src/Dungine.csproj`, `src/app.manifest`, `src/ProjectInfo.cs`, `Game/Game.json` (window title "Dungine 0.3.1"), `TitleScreen.json` (title screen "Dungine v0.3.1") and its test. Nothing needed changing.
- Reviewed `AGENTS.md`, `CLAUDE.md` and `.github/agents/`. The owner asked for suggestions, so nothing in them was rewritten; the suggestions are listed below.
- Split the combined 0.3 release notes into [`rn0.3.0.md`](../../rn/rn0.3.0.md) and [`rn0.3.1.md`](../../rn/rn0.3.1.md), and repointed the links to them.
- Updated the README, manual, changelog, release notes, known issues and the making-of index. Several statements had gone stale: the manual's dungeon screen still had the party portraits, compass and log (removed in chapter 018); New Game still showed the intro placeholder (it now plays the Dudeburg story); the manual and README counted three floors where there are seven; and the test count was from 0.3.0.
- Added the 0.3.1 features that were missing from the changelog and release notes: the Dudeburg intro (chapters 002 to 017), the zombie and skeleton emergence before combat (chapters 023 to 033), the dirt floors and rock ceilings (chapters 021 and 024), and the map editor's palette, tools, walls, undo, inspector, floor tabs and tutorial (chapters 035 to 039).

## Suggested changes to the agent files

Not applied. For the owner to decide:

1. **Startup in the conventions file.** The Shovelchick Games image now holds for four seconds while "Software" becomes "Games" in orange (`wordmark` in `Game/StudioLogo/StudioLogo.json`, chapter 034). The file still says three seconds.
2. **New Game in the conventions file.** `Game/Flow.json` runs StudioLogo, Title, Intro, Town, and the Intro is now the Dudeburg story (`DudeburgIntroScene`), not a placeholder. The "Title screen, town and voices" section should say so.
3. **Registry rule in the conventions file.** The map editor's palette and inspector are built from `DungeonCrawler/Registry/Tiles.json` and `Objects.json`, so a new tile or object is a data change with no editor code. This fits "AppData-first design" and is worth a line there.
4. **A closing checklist.** The version is written in five code and data files, the title test, and six documents. Doing that by hand twice has been error-prone. A short "closing an iteration" list in the conventions file would make the next close quicker.
5. **Version facts in `CLAUDE.md`.** `CLAUDE.md` repeats the version and the title text, which also live in the conventions file. Pointing `CLAUDE.md` at the conventions file for the version would leave one place to update.
6. **Why the conventions are copied.** The conventions file says it is copied "because `AGENTS.md` here does not contain it". `AGENTS.md` is now the routing file, so the sentence should say the conventions file is the one kept current for this game.
7. **Missing pointers in `AGENTS.md`.** It has no Dungine build and test commands and no mention of making-of chapters. A line under "Execution and verification" for `dotnet build src/Dungine.slnx` and `dotnet test src/Dungine.slnx`, and one under "Completion report" for a making-of chapter, would close that gap.
8. **Two unreferenced files.** `.github/agents/Repository-Changelog.md` and `.github/agents/GitHub-CommitMessage.md` are not in the routing table and nothing links to them. Either add them to `AGENTS.md` (the changelog one fits `docs/CHANGELOG.md`) or remove them.

## What carries forward

- The map editor reads its tiles and objects from the registry, so a new kind of tile or object is a data change. Undo keeps a snapshot of the whole floor, so every edit can be undone without writing a reverse for it (chapters 035 to 037).
- The editor's tutorial is data: its pages and animations are scripts in `Tutorial.json`, and the animations are tested without a screen (chapter 039).
- The dungeon screen is only the view now. Portraits, compass and log are gone, and the debug map is hidden by default (chapters 018 to 020).
- Pictures rendered offscreen catch layout faults but not feel. Input, motion, sound and the zombie and skeleton timing still need the owner at the keyboard.

## Verification

On macOS, on commit `0a6b710` with this closing's documentation changes:

- `dotnet build src/Dungine.slnx`: 0 warnings, 0 errors.
- `dotnet test src/Dungine.slnx`: 423 passed, 0 failed.

The game was not played and nothing was published. The map editor, the Dudeburg intro and the animations were checked only in pictures, as their chapters record. Chapters 018 and 035 to 039 still say "in progress" in their status lines, because the owner has not yet looked at them on screen.

## Pictures and attachments

None.

## What's next

The owner reviews the suggestions above, commits the documentation, and decides what the next iteration holds.
