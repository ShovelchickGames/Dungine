<!-- 261211_code -->
<!-- 261211_documentation -->

# 008: Torches that flicker on their own

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering

## The goal

Each torch should flicker on its own timing, and the torchlight on the walls near it should flicker noticeably and realistically, not in step with every other torch.

## What we did

- `DungeonFloor.TorchSeed` gives every torch its own number from its cell, side and slot (a wall torch, or the left or right torch of a door). The view carries it on each torch and glow face (`DungeonFace.TorchSeed`).
- `DungeonFloor.TorchFlicker` scales each torch's light as it is added up in `LightAt`, so a wall brightens and dims with the torches that reach it. The old single flicker shared by every torch is gone.
- `DungeonScene` gives each torch its own flicker (`FlickerOf`: three wandering waves, a different pace and starting point per torch, dipping to about half and rising above full) and its own flame frame and speed (`FlameOf`). The glow behind a torch follows the same flicker.

## Decisions and trade-offs

- **Decision:** the scene sets a flicker function on the floor, rather than passing one through every view call, because `LightAt` is used in a dozen places in the view geometry.
- **Decision:** a flame's speed varies by about 15% either way, so two torches that happen to start close never stay together.

## Verification

`dotnet test src/Dungine.slnx` passes (424), including a new test for the seeds and the flicker. Not yet checked by the owner on screen.

## What's next

Tune how strong the flicker is once seen in the dungeon.
