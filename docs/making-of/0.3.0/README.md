<!-- 261207_code -->
<!-- 261208_documentation -->

# The Making of Dungine 0.3.0

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](../../CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

Dungine 0.3.0 carries on from [0.2.3](../0.2.3/README.md).

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-version-0-3-0/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

Numbering starts at 001 for each version. The next free number is 040.

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-07 | [Version 0.3.0](001-version-0-3-0.md) | The version, title screen and title bar become 0.3.0, and iterations go by version number. |
| 002 | 2026-12-07 | [The code is named Dungine](002-the-code-is-named-dungine.md) | The solution, projects, namespaces and executable are renamed from TheVampireAndHisDog. |
| 003 | 2026-12-07 | [Map editor buttons move left](003-map-editor-buttons-move-left.md) | Save and Close sit side by side at the bottom left, below the legend. |
| 004 | 2026-12-07 | [Map editor icon rows](004-map-editor-icon-rows.md) | The legend merges into the options panel: each line is an icon followed by its tick boxes. |
| 005 | 2026-12-07 | [Tooltips, off-white column, clickable icons](005-map-editor-tooltips-and-clickable-icons.md) | Icons get tooltips, the left column turns off-white, and eight options are switched by clicking their icon. |
| 006 | 2026-12-07 | [Paired teleporters, yellow columns](006-map-editor-paired-teleporters.md) | Teleporters are made by clicking two squares and work both ways; stairs are clicked; the columns turn light yellow. |
| 007 | 2026-12-07 | [Compass doors, icon outlines](007-map-editor-compass-and-icon-outline.md) | Doors and the light source become a compass, inaccessible is clicked, hazards share a line, icons get a black outline. |
| 008 | 2026-12-07 | [No direction letters](008-map-editor-no-direction-letters.md) | The N, E, S and W letters beside the compass tick boxes go; the box positions say the direction. |
| 009 | 2026-12-07 | [Grid numbers](009-map-editor-grid-numbers.md) | Small column and row numbers run along all four sides of the grid. |
| 010 | 2026-12-07 | [Door arrows, centred boxes, stairs beside doors](010-map-editor-door-arrows-and-stairs-placement.md) | One-way arrows match the two-way ones, compass boxes are centred, and the stairs join the hidden door rows. |
| 011 | 2026-12-07 | [Cell tooltip](011-map-editor-cell-tooltip.md) | The cell information becomes a small tooltip over the hovered square; the Grid line goes. |
| 012 | 2026-12-07 | [Floor dropdown](012-map-editor-floor-dropdown.md) | The floor chooser is a dropdown of all floors; "+" and "-" act on the shown floor, with a question before removing. |
| 013 | 2026-12-07 | [Key and door link](013-map-editor-key-door-link.md) | The Key loses its text box and links to one door; a locked door needs its own silver key in the game. |
| 014 | 2026-12-07 | [Icon size and chest](014-map-editor-icon-size-and-chest.md) | Icons match the grid square with a 2px border, compass boxes shrink, the Chest is new, and the Seal, Pit and Chute get new art. |
| 015 | 2026-12-07 | [Intro hotspots, session modes and key tooltips](015-intro-hotspots-and-session-modes.md) | Startup screens skip only on a hotspot; debug and design modes switch on by clicking; key tooltip names its door. |
| 016 | 2026-12-07 | [Spoken mode announcements](016-mode-announcer-voices.md) | Debug and design modes announce themselves in two code-made announcer voices, once. |
| 017 | 2026-12-07 | [One announcer voice](017-one-announcer-voice.md) | Both mode lines are spoken by one hand-tuned formant announcer with a hall echo. |
| 018 | 2026-12-07 | [An arena announcer style](018-arena-announcer-style.md) | The announcer gains a deep, growling fighting-game style; the earlier voice stays as `Classic`. |
| 019 | 2026-12-08 | [Floors up to 32×32](019-floors-up-to-32.md) | A floor can be 32×32; the editor grid, the blank floor and floors inserted with "+" follow. |
| 020 | 2026-12-08 | [Zooming the grid](020-map-editor-zoom.md) | The mouse wheel zooms the editor grid, down to 8×8. |
| 021 | 2026-12-08 | [Entrance and exit](021-entrance-and-exit.md) | IN marks where the party starts; stepping onto OUT returns to the town. |
| 022 | 2026-12-08 | [Save every changed floor](022-save-every-changed-floor.md) | Floors keep unsaved edits, and SAVE asks, then writes them all. |
| 023 | 2026-12-08 | [The agent files move into .github](023-agent-files-move.md) | `agents/` becomes `.github/agents/`, and `AGENT.md` is deleted. |
| 024 | 2026-12-08 | [The lore is removed](024-the-lore-is-removed.md) | The documents in `docs/lore/` are deleted; only the empty folder stays. |
| 025 | 2026-12-08 | [The solution moves into src](025-the-solution-moves-into-src.md) | `Dungine.slnx` is now `src/Dungine.slnx`. |
| 026 | 2026-12-08 | [A mini-map and smaller controls](026-mini-map-and-small-controls.md) | The editor gains a mini-map; the floor controls shrink, SAVE joins them and CLOSE matches it. |
| 027 | 2026-12-08 | [Floors and a single column](027-floors-and-a-single-column.md) | LEVEL becomes FLOOR, floors stop at 99, the floor bar is restyled and the options move left. |
| 028 | 2026-12-08 | [Pick, then place](028-pick-then-place.md) | Options are always shown and can be picked before a square; "+" asks where and how big; the ponytail goes to the next intro. |
| 029 | 2026-12-08 | [Three dungeon door styles](029-dungeon-door-styles.md) | The visible two-way door gains rectangular oak and steel plate styles. |
| 030 | 2026-12-08 | [Drag, paint, clear and quit](030-drag-paint-clear-and-quit.md) | The grid drags, darkness paints, Delete clears a square, and Mac Quit no longer asks. |
| 031 | 2026-12-08 | [The swinging EXIT sign](031-swinging-exit-sign.md) | OUT cells get a ceiling-hung red cylinder that lights nearby surfaces. |
| 032 | 2026-12-08 | [Components, glow and the entrance sign](032-components-glow-and-the-entrance-sign.md) | The right column gains a heading, selections glow, and the entrance can have an exit and its sign. |
| 033 | 2026-12-08 | [Four stone wall textures](033-stone-wall-variants.md) | Four matching masonry textures are randomized per wall and saved with the floor. |
| 034 | 2026-12-08 | [Quick taps and the entrance boxes](034-quick-taps-and-the-entrance-boxes.md) | A short tap is no longer lost, and an entrance box's words tick it. |
| 035 | 2026-12-08 | [A softer exit glow](035-a-softer-exit-glow.md) | The sign itself glows; its walls and ceiling take a slight tint and the floor none. |
| 036 | 2026-12-08 | [Combat squares play a card game](036-combat-squares-play-a-card-game.md) | Stepping onto a combat square opens the card board; the dungeon carries on afterwards. |
| 037 | 2026-12-08 | [Localized exit reflections](037-localized-exit-reflections.md) | Small red patches on walls and ceiling follow the bulb as it swings. |
| 038 | 2026-12-08 | [Larger exit reflections](038-larger-exit-reflections.md) | The red wall and ceiling patches are wider, taller and brighter. |
| 039 | 2026-12-08 | [Closing 0.3.0](039-closing-0-3-0.md) | The documents are brought up to date and the iteration closes. |
