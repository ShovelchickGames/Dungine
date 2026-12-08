<!-- 261207_code -->
<!-- 261207_documentation -->

# 003: Map editor buttons move to the left

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, layout

## The goal

The owner asked for the Save and Close buttons on the Dungeon Crawler Map Editor to sit on the left side, below the legend.

## What we did

- `MapEditorLayout` now puts Save and Close side by side at the bottom of the left column, with the legend moved up above them and the floor list and message line following the legend.
- Close left the top of the right column. The button size still comes from `buttonWidthFraction` and `buttonHeightFraction` in `DungeonCrawlerMapEditor.json`; the width now means each button's share of the left column less the gap.
- The layout tests follow.

## Verification

Built with no warnings and all 313 tests passed (macOS). The editor window was not checked by eye.
