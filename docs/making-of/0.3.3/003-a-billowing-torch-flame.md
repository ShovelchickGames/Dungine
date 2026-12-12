<!-- 261212_code -->
<!-- 261212_documentation -->

# 003: A billowing torch flame

- **Date:** 2026-12-12
- **Status:** Done (waiting for the owner to see it move in the game)
- **Area:** rendering

## The goal

After seeing the first torch particles ([chapter 002](002-the-particle-system-and-torch-embers.md)), the owner asked for fewer cinders and more flickering flame and tips. The owner also sent a photograph of a torch to show how the flame should look: tall and broad, made of twisting, translucent sheets of flame with brighter folded edges, a gold-white heart down in the head, and ragged licks tearing off at the top. Ours was a narrow, candle-like spike.

## What we did

- `Flame` in `src/Scenes/TorchArt.cs` was rewritten. It now paints a broad, hot body wrapped round the pitch-soaked head, and from it six tongues: sheets of flame that each start at their own height, twist up on their own wave, flicker at their own beat and spread as they climb. Each sheet is brighter just inside its edges, where a fold of flame is seen edge on. Higher up, looping turbulence tears the flame into separate ragged licks, with faint soot above. It still loops seamlessly over the 144 frames the dungeon makes at start, so nothing else changed.
- The flame-tip particles (`TorchFlameTips.json`) were made smaller, thinner and fewer, and start higher, since the tongues now do most of the flickering. The cinders stay at two or three a second.
- The photograph was used only as a reference for the look; it is not in the game or the repository.

## Decisions and trade-offs

- **Decision:** keep painting the flame from numbers, as before, rather than drawing frames by hand or tracing the photograph, so it stays the engine's own and still fits any torch size.
- **Decision:** the sheets are partly see-through, like the photograph's, but opaque enough to hold their shape against a brightly lit wall, where fully faint sheets were lost.

## Pictures and attachments

Eight moments of the new flame on the painted fixture, over a dark wall:

![Eight frames of the new flame](assets/003-a-billowing-torch-flame/flame-frames.png)

In the dungeon, close up, four moments a quarter of a second apart, with the flame tips and cinders:

![The new flame in the dungeon](assets/003-a-billowing-torch-flame/flame-in-dungeon.png)

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 475 tests, including the torch picture's own tests. The pictures were drawn offscreen with the real `TorchArt` and `DungeonScene`. The game was not launched, so the owner has not yet seen the flame move.

## What's next

The owner watches the torch in the game; the flame's numbers in `TorchArt` and the two particle files can then be tuned.
