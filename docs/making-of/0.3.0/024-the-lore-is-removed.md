<!-- 261208_code -->
<!-- 261208_documentation -->

# 024: The lore is removed

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** docs

## The goal

The owner asked for the lore to be removed, leaving the folder in place.

## What we did

- The six documents in `docs/lore/` are deleted, and the folder holds only `.gitkeep`.
- The links and mentions that pointed at them are gone from the README, the FAQ, the AppData guide and the series conventions.

## Decisions and trade-offs

- **Decision:** past chapters and changelog entries keep their mentions of the lore as history.
- **Decision:** the worldbuilding agent file stays, since it says where new lore goes.
- **Decision:** no code or game data changed. The game never read the lore, and the colors that `Mob-Colors.md` listed are in each character's and mob's data file.

## Verification

`dotnet build` had no warnings or errors and all 334 tests passed on macOS. A search found no other current mention of `docs/lore/` outside the worldbuilding agent file.

## What's next

Nothing.
