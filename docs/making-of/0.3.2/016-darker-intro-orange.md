<!-- 261211_documentation -->

# 016: Darker Shovelchick Games orange

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** content

## The goal

The owner asked for the orange of the "Shovelchick Games" wording in the startup intro to be darker, almost brown.

## What we did

- In `src/AppData/Game/StudioLogo/StudioLogo.json` the wordmark's `toColor` went from `#D9640B` to `#8C4A12`. No code changed, because the colour is data.

## Decisions and trade-offs

- **Decision:** `#8C4A12`, a deep burnt orange that still reads as orange and not as plain brown. If it is too brown or not brown enough, only that one value changes.

## Verification

Built with `dotnet build src/Dungine.slnx`. The owner checks the colour in the running game.

## What's next

The owner confirms the colour.
