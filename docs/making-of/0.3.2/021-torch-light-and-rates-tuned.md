<!-- 261211_code -->
<!-- 261211_documentation -->

# 021: Torch light and the graphics rates, tuned

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering, content

## The goal

The torches were still too even and too slow to read as fire. The owner asked for the light to be warmer and the flames to be drawn with more detail, and for the Classic and Classic + stops of the graphics slider to animate more slowly.

## What we did

- `src/Scenes/TorchArt.cs` was refined again: the glow, the flame and the sparks are drawn with more detail (138 lines changed, most of them in the drawing code).
- `DungeonScene.Lit` makes the torchlight warmer. The light's colour goes from `(1.9, 1.4, 0.8)` to `(2.1, 1.25, 0.55)`, so lit walls, floors and ceilings lean further towards amber-orange.
- The graphics stops in `Genre/DungeonCrawler/UI/DungeonCrawlerUI.json` run slower: Classic from 3 to 1 frame a second, and Classic + from 15 to 12. Modern stays at 60.
- `Engine.pak/README.md` and `tests/Dungine.Tests/DungeonOptionsTests.cs` follow the new rates.

## Decisions and trade-offs

- **Decision:** Classic at 1 frame a second makes its torches a slow, deliberate flicker. It is the stop that suits a dim, old-style dungeon; Classic + and Modern are there for smoother flames.
- **Decision:** the warmth is set in the code's `Lit` colour, not in the data, because it is one formula used by every lit surface. It is the one value to change if the light is too orange.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 451 of 451 on 2026-12-11. The new light and flames were not checked in the running game.

## What's next

Look at the torches in the running dungeon, on Classic and on Modern. If Classic is too slow to read as fire, change its `framesPerSecond` and nothing else.
