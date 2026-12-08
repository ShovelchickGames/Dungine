<!-- 261207_code -->
<!-- 261207_documentation -->

# 013: Map editor key and door link

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, floor format, dungeon view and movement

## The goal

The owner asked for the Key's text box to go and for a key to open one door: click a square, click the Key icon, click a door; a silver key lies on the ground in the game, the door needs it, and the editor draws a line from the key to its door.

## What we did

- The Key row is a click-to-toggle icon with no text box. Clicking it on a plain square places the key and asks for the door (`text.keyPending`); clicking it again, or Esc, cancels and leaves an unlinked key. On a key it takes the key away.
- Click rule for the door: click the square the door is on, near the door's edge. The side of that square nearest the pointer is the edge; if it is a door of any kind (hidden or one-way too), the key is linked, otherwise `text.notADoor` shows and the editor keeps waiting.
- Floor JSON: a note on a key cell may hold `"keyDoor": { "x", "y", "side" }`, named like `hidden` entries. Validation refuses a `keyDoor` on a non-key, off the floor, or on an edge that is not a door. The editor drops bad links on load and cuts a link when its door, key or cell is removed. The old `"key"` name is read and ignored, never written.
- The editor draws a line from the selected key to its door (the same line style as the teleporter link).
- The game: a locked door (one a key links to) blocks the step unless the party holds a key linked to it; no other key opens it (`DungeonFloor.CanStep` takes the held keys). Stepping onto a key picks it up (held per floor, `text.keyTaken`); the silver key (`view.keyColor`) is a small slab on the floor, and picked-up keys are not drawn. A blocked locked door says `text.locked`.

## Assumptions

- Several keys may link to one door; a key links to one door. A key with no door opens nothing.
- Held keys last for the session only; they are not saved.
- Shipped floors had no key names, so nothing needed migrating.

## Verification

- New tests cover linking, replacing and cutting links, saving and reading back, validation, and the locked-door rule. `dotnet build`: 0 warnings; `dotnet test`: 319 passed, 0 failed.
