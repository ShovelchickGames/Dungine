<!-- 261207_code -->
<!-- 261207_documentation -->

# 004: Map editor legend and tick boxes become icon rows

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, options panel

## The goal

The owner asked for the legend (`{ICON} %Description%`) and the tick boxes (a title above `[]N []E []S []W`) to become one row: `{ICON} []N []E []S []W`.

## What we did

- The legend under the floor list is gone, with its words in `DungeonCrawlerMapEditor.json`, `legendRowFraction`, `MapEditorLegendText` and its layout. The floor list and the message line now end just above the Save and Close buttons.
- Each line of the options for the selected cell starts with its icon (the same swatch the legend drew), followed by its tick boxes. Doors and the light source have `[]N []E []S []W`; the rest have a plain `[]`, and a message, comment, key, combat or teleporter keeps its text box or list. Headings and the option words they used are removed.
- Stairs and rotators share a line with two icons and two tick boxes. The message line shows both its sign and post icons.
- The options now take 18 lines instead of 24, so each is taller.

## Assumptions

- The legend's "wall" entry has no tick box, so it is dropped.
- The teleporter keeps the words START and END, since its two tick boxes would otherwise be told apart by nothing.

## Verification

Built with no warnings and all 312 tests passed (macOS). The editor window was not checked by eye.
