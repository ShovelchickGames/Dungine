<!-- 261207_code -->
<!-- 261207_documentation -->

# 005: Map editor tooltips, off-white left column and clickable icons

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, options panel

## The goal

The owner asked for tooltips on all the icons, an off-white left column, and no tick box for darkness, magic seal, pit, chute, rotate CW and CCW, key and combat: clicking their icon adds the component.

## What we did

- Hovering an icon in the options panel shows a tooltip (its old legend words) beside the pointer. The words are `text.tooltips` in `DungeonCrawlerMapEditor.json`, by icon key; the box and text colours are `tooltipColor` and `tooltipTextColor`.
- The space left of the grid is painted `leftColumnColor` (off-white). The message line and the floors not shown use `leftColumnTextColor` so they can be read on it.
- The eight listed icons are the options themselves: clicking one turns the option on, and clicking it again turns it off, as the tick box did. An icon whose option is on is outlined in the selected colour; one under the pointer gets a lighter outline. Key and combat keep their text box and list.
- A line with no tick box no longer stretches its icon across the panel.

## Assumptions

- Clicking an active icon removes the component (the same as unticking).
- "Rotate CW" and "Rotate CCW" are two icons on one line.

## Verification

Built with no warnings and all 312 tests passed (macOS); the options-panel test now checks every icon has a tooltip and the eight options have no tick box. The editor window was not checked by eye.
