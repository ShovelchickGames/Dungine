<!-- 261211_code -->
<!-- 261211_documentation -->

# 003: A wispier torch flame

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering

## The goal

Make the torch flame look like a real one: tall, wispy and layered, orange and yellow with a bright core, rising from a glowing ember head. Two more items follow, one at a time: each torch flickers on its own timing, and torches make the walls behind them flicker.

## What we did

`Flame` in `src/Scenes/TorchArt.cs` now stacks four teardrop layers, wide and orange outside to narrow and pale inside. Each sways and swirls a little out of step with the others, with streaks of hotter and cooler gas running up them, and three thin tongues lick up the sides. A glowing orange rim (`Embers`) sits along the top of the head. The flame loops seamlessly over its 144 frames as before.

## Decisions and trade-offs

- **Decision:** keep the painted head and stick from `TorchFixture.png` and change only the code-drawn flame and ember rim. A charred head would need new fixture art.
- **Decision:** the flame is taller, so the tests that read the flame's heart and lean look higher up the picture (`TorchArtTests`).

## Pictures and attachments

![Four frames of the new flame](assets/003-torch-flame/flame-frames.png)

## Verification

Rendered frames of the flame over the fixture and looked at them; `dotnet test src/Dungine.slnx` passes (423). Not yet checked by the owner on screen in the dungeon.

## What's next

Per-torch flame timing, then flickering light on the walls behind torches.
