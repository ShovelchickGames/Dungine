<!-- 261207_code -->
<!-- 261207_documentation -->

# 011: Map editor cell tooltip

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** Dungeon Crawler Map Editor, cell information

## The goal

The owner asked to move the cell information from the top of the right column to a small tooltip over the hovered square, and to drop the "Grid" line.

## What we did

- Hovering a cell of the floor shows a tooltip below and right of the pointer (the other side near the window's edge) in the icon tooltips' colours, in small text (`infoTextFraction`, now 0.017). It lists the cell, type, four edges, teleporter, start and notes.
- The "Grid" words and the grid position are gone, with `infoLines` and the `outside` word. The info area is now the right column, and the options start at its top.

## Assumptions

- A square off the floor, or with no floor loaded, shows no tooltip (it used to say "outside the floor").
- While a question or the mob list is open, the tooltip stays hidden.

## Verification

`dotnet build` and `dotnet test`: 0 warnings, 316 tests pass, with the cell information test changed for the new lines. The drawing was not looked at on screen.
