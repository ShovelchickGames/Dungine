<!-- 261211_code -->
<!-- 261211_documentation -->

# 011: Smooth movement

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** dungeon view, AppData

## The goal

Moving in the dungeon (forward, back, sideways, turning) should have a more fluid option. The player chooses between the old instant steps and a smooth mode with a setting in a file, for now.

## What we did

- `movement` in `DungeonCrawlerUI.json`: `mode` (`step` or `smooth`), `stepSeconds` and `turnSeconds`. A file with no `movement` gets `step`, and the shipped file says `step`, so nothing changes until someone edits it.
- `DungeonMotion` (new) is one step or turn being shown. The party's square is still settled at once, so stairs, teleporters, keys and fights work as before; the motion only works out what the view shows on the way. Anything that is not one clean step or turn (a wall, a stair, a warp, a fight) is shown at once.
- A step moves the viewpoint through the square, eased at both ends. `DungeonViewGeometry.Build` got `forward` and `lateral` offsets for that. The view is built from whichever square the viewpoint is in, so the walls are still drawn in the right order.
- A turn is drawn twice, facing the old way and the new, into two pictures (`DungeonTurnBlend`). The window shows them swung together a strip at a time, with the seam between them sweeping across as the turn goes on, so the first and last frames match the ordinary view exactly.
- A key pressed during a motion is kept (one) and played when it ends.

## Decisions and trade-offs

- **Decision:** the turn is a picture swing, not a true 3D rotation, because the view is built square by square from the party's facing and has no real 3D camera. It looks right for a quarter turn this short; the cost is some stretching at the top and bottom edges in the middle of a turn.
- **Decision:** a fight or a stair after a step starts at once, without the walk first.
- **Decision:** the file setting is the only switch for now; there is no menu for it.

## Verification

`dotnet test src/Dungine.slnx` passes (434), including new tests for which moves animate, where the viewpoint is on the way, and the turn mapping. Frames of a step, a strafe and a turn were drawn off screen and checked in pictures. Not yet checked by the owner on screen.

## What's next

Try it with `"mode": "smooth"`, then tune `stepSeconds`, `turnSeconds` and the easing.
