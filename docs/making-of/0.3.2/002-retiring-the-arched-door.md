<!-- 261211_code -->
<!-- 261211_documentation -->

# 002: Retiring the arched door

- **Date:** 2026-12-11
- **Status:** In progress
- **Area:** rendering, map editor

## The goal

Take the coded arched door out of use for now, and revisit it later. Floor files that still name `door.arched` must keep loading.

## What we did

The game no longer paints the arched door, and the map editor no longer offers it. A floor that names `door.arched` (Floor01 does) loads as before and shows the oak door in its place. New doors the editor places default to oak.

## What was removed, and how it comes back

Kept in place so it can return, none of it drawn or offered now:

- `DoorArt.Paint` in `src/Scenes/DoorArt.cs`, the code that paints the arch, planks, hinges and ring (a test still uses it).
- The `Arched` value of `DungeonDoorStyle`, the `door.arched` tile in `src/AppData/DungeonCrawler/Registry/Tiles.json`, and the `doorColor`, `doorIronColor` and `doorFrameColor` colours in `DungeonCrawlerUI.json`.

Taken out of use:

- `DungeonScene.cs`: the `Arched` entry of the door pictures now points at the oak picture instead of calling `DoorArt.Paint`. To bring it back, paint it again there.
- `MapEditorScene.cs`: the arched preview picture, and the arched row in the door style choices. To bring it back, stop filtering `Arched` out in `MapEditorLayout.DoorOptions` and add the preview.
- `EditorTool.Apply` and `FloorEditor.Toggle` default to the oak door rather than the arched one.

## Decisions and trade-offs

- **Decision:** keep the tile, enum value and settings rather than delete them, so no floor file breaks and the door can come back without redrawing it.
- **Trade-off:** `DoorArt.Paint` stays as code nothing in the game calls.

## Pictures and attachments

None.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 423 tests (the door options test now expects two styles, not three). The game was started for the owner to check by eye; I have not seen the screen.

## What's next

The owner checks the arched doors now show as oak, then the next items: the door perspective, and the door frames.
