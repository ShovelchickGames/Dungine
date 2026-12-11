# CLAUDE.md

Start with [AGENTS.md](AGENTS.md): it routes each kind of task to a specialist in `.github/agents/`. Load the specialists you need, not all of them. [.github/agents/Dungine-Series-Conventions.md](.github/agents/Dungine-Series-Conventions.md) holds this game's conventions and is the one to read first for anything about layout, data or naming.

## Facts agents tend to miss

- The project is Dungine, a C# .NET 11 MonoGame game in this repository, `SCG/Dungine`, at version 0.3.2.0 (opened on 2026-12-11, after 0.3.1 closed that day); the title screen reads "Dungine v0.3.2". Name iterations by version number only, with no codenames. Code, namespaces and project files are named `Dungine`; only the preferences folder keeps the old name `TheVampireAndHisDog` (see "Project and iteration names" in the conventions file).
- Retired iterations (such as 0.1.0 The Knight and 0.1.1 The Wizard) are in the `AlphaBetaVersions` repository, without Git history; their making-of stays here. See "Retired iterations" in the conventions file before retiring another.
- Data shared by every game of a genre (doors, torches, the map editor, card frames) goes in `Engine.pak/*`; data of one game (its world, characters, card sets, floors, voices) goes in that game's `<GameName>.cart/` (now `NonameWorld.cart/`), laid over `Engine.pak` (for now by a build-time copy into `AppData`); engine logic goes in the source code. Define a feature's data first, then have the code read it.
- Keep the keyword names and rules (see the conventions file); the Everwoven are the main characters of Vielloom; the game spans many genres.
- TheLight's town, characters, opponents and mobs came across as placeholders. New Game on the title screen leads to the intro placeholder and then the town (see `Game/Intro/Flow.json`); voices live in `src/Audio`, `AppData/Audio/Voice` (the cart's) and `AppData/Game/Audio/Voice` (the engine's).
- Building and testing need the .NET 11 SDK: from the repository root, `dotnet build src/Dungine.slnx` and `dotnet test src/Dungine.slnx`. If you cannot run them, say so plainly and do not claim a change works.
- Read a file back after writing it to confirm it saved, and keep its line endings.
- Follow the file header stamps (`// YYMMDD_code`, `// YYMMDD_documentation`) described in the conventions file.
- Every meaningful step gets a making-of chapter in its version's folder, `docs/making-of/<version>/` (such as `0.3.2/`), and a row in that folder's README. Chapters restart at 001 for each version.
- Work one item at a time, and do not start the next item until the owner asks.

## Review checklist

DRY; .NET 11/C# and MonoGame best practices; performance; detailed names; formatting and maintainability; missing tests; complete XML docs; remove unused code.

<!-- 261208 -->
