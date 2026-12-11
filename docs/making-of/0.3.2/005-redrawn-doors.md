<!-- 261211_code -->
<!-- 261211_documentation -->

# 005: Redrawn doors with matching frames

- **Date:** 2026-12-11
- **Status:** Done, awaiting a look on screen
- **Area:** rendering, content

## The goal

After [chapter 004](004-wider-doors.md) the wider doors looked stretched, and the oak door's frame was still stone. Redraw the pictures so nothing is stretched, and make each frame the same material as its door, but different enough to tell frame from door.

## What we did

`OakDoor.png` and `SteelDoor.png` in `src/AppData/DungeonCrawler/Asset/` are rebuilt from the old pictures (kept as `OakDoor-old.png` and `SteelDoor-old.png` in this chapter's assets folder):

- **Wider by adding, not stretching.** A door leaf is cut open at a plank seam (oak) or a rivet gap (steel), and a copy of that slice is inserted twice. Each picture is a double door: the left leaf is the old door, and the right leaf is its mirror, so the rings and handles meet at a centre seam.
- **Frames.** The oak frame is cut from the door's own planks, with the grain turned along the lintel, then darkened and given a lit outer edge and a shadow where it meets the door. The steel frame is cut from the door's own plate, lightened and cooled a little, with rivets lifted from the old picture along the posts and lintel.
- **Size.** The pictures are 960 pixels wide, about 840 tall, down from 1934 wide, so the game's fit does not alias.

`DoorArt.FitToWall` now keeps the picture's shape: it scales it to fit inside 86% of the wall's width and 89% of its height, and no longer stretches it to a fixed box. The door is a little shorter than the wall, so a strip of stone shows above it. The width is 86%, down from the 92% of chapter 004, so the torches beside a door stay clear of the frame.

## Decisions and trade-offs

- **Decision:** double doors, because a single door that wide would have needed far more stretching or a lot of repeated planks.
- **Trade-off:** the repeated slices can show as faint vertical joins in the steel plate; the oak hides them in the planks.
- **Not done:** the old stone-framed look is gone from both doors; it lives only in the `-old` pictures here.

## Pictures and attachments

`assets/005-redrawn-doors/`: `oak-after.png` and `steel-after.png` (the game, drawn off screen) and the two old door pictures.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests. I drew the oak door at 6,21, the steel door at 0,26 and a door seen from the side off screen and looked at them; I did not look at the running game.

## What's next

The owner checks the doors and frames in the game. The arched door's frame colour setting is unused now, and `DoorArt.Paint` is only kept for a test; both can go when the arched door is dropped for good.
