<!-- 261208_code -->
<!-- 261208_documentation -->

# 025: The solution moves into src

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** tooling, docs

## The goal

The owner asked for the solution file to live in `src/`.

## What we did

- `Dungine.slnx` is now `src/Dungine.slnx`, with its three project paths made relative to `src/`.
- The build and test commands in the README and the conventions file name the new path, as does the conventions file's repository layout. The changelog has an entry.

## Decisions and trade-offs

- **Decision:** the repo-wide files (`global.json`, `nuget.config`, `Directory.Build.props`, `.config/`) stay at the root.
- **Trade-off:** a bare `dotnet build` or `dotnet test` at the root no longer finds a solution, so name `src/Dungine.slnx`. Inside `src/`, a bare `dotnet build` now builds the whole solution, tools and tests included.
- **Decision:** past chapters and changelog entries keep the paths they were written with.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, `dotnet test src/Dungine.slnx` passed all 334 tests, and a bare `dotnet build` inside `src/` succeeded. The game was started with `dotnet run --project src/Dungine.csproj` and opened its window; nothing was clicked through. Publishing was not run.

## What's next

Nothing.
