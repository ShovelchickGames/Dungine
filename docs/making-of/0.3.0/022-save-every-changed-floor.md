<!-- 261208_code -->
<!-- 261208_documentation -->

# 022: Save every changed floor

- **Date:** 2026-12-08
- **Status:** Done, except the check on screen
- **Area:** tooling

## The goal

The owner asked that SAVE write all floors with unsaved changes, after asking.

## What we did

- `FloorEdits` (new) keeps each opened floor, so changing floors no longer asks to save or discard.
- SAVE names the changed floors and writes them on YES. Changed floors are marked "*" in the list.
- CLOSE, "+" and "-" ask about every changed floor.

## Decisions and trade-offs

- **Decision:** Esc with nothing open and unsaved changes asks the same save question instead of leaving the dungeon.
- The window's own Close button still asks only whether to leave, and does not warn about unsaved changes, as before.

## Verification

`dotnet test`: all 334 tests passed. The save question was checked in a picture of the editor drawn off screen; the others were not seen.

## What's next

The owner tries it.
