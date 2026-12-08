<!-- 261207_code -->
<!-- 261207_documentation -->

# 006: Map editor yellow columns, clickable stairs and paired teleporters

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, floor data, crawler movement

## The goal

The owner asked for light-yellow left and right columns, no tick box for the stairs, and a single Teleporter icon that works by clicking a square (A), the icon, then a second square (B); entering either square teleports the party to the other. The old Start/End teleporter components go.

## What we did

- Both columns are painted light yellow (`leftColumnColor`, new `rightColumnColor`); the cell information and the N/E/S/W letters use the dark column text colour.
- The stairs up and stairs down icons are options themselves, clicked on and off like darkness.
- The Teleporter icon: with A selected, clicking it outlines A and the message line asks for the other square (`text.teleporterPending`); clicking B joins them (`FloorEditor.Pair`), and B becomes the selected square, with the link line drawn. Esc, the icon again, or A again cancels. Clicking the icon on a square that already has a teleporter cuts it. Pairing a square that is already in a teleporter cuts the old one; rock and off-floor squares are refused.
- The floor file keeps a teleporter as one `warps` entry (`from`, `to`), now meaning both ways. The editor holds a `Partner` on each end instead of the Start/End role and number; the number boxes and the `start`/`end` words are gone.
- The crawler teleports the party to the partner when it steps into either end, keeping its facing. Arriving does not trigger again: it has to step off and on, as with stairs.
- Floors with old one-way Start/End warps open as two-way pairs; a warp that reuses a square already paired is dropped. None of the shipped floors has warps. `src/AppData/README.md` documents all this.

## Assumptions

- "Remove the Teleporter icon, and the Start/End components" and "the Teleporter icon now works like this" were read as: remove the old Start/End components and keep one Teleporter icon with the new workflow.
- "Vice-versa" means a teleporter is two-way.
- A square is in at most one teleporter.

## Verification

Built with no warnings and all 314 tests passed (macOS): pairing, re-pairing, refusals, cutting, rock, round trip, old-warp migration, two-way `WarpFrom` and the options panel. The editor window and the crawler movement were not checked by eye.
