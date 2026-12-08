<!-- 261208_code -->
<!-- 261208_documentation -->

# 032: Components, glow and the entrance sign

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Map editor, dungeon rendering and play

## The goal

Tidy the editor's right column, mark selections with a rotating glow, and let the entrance be a way out with its own hanging sign.

## What we did

- The right column is headed COMPONENTS. The visible two-way door's sides are N, then W and E, then S, and its left-column icon is 48 pixels with no tick boxes.
- A light circles the selected square, the options in use and the chosen door style, in place of the gold border.
- Tooltips use the regular font, smaller.
- The entrance has four settings: allow exit, show the exit sign, sign lit, sign swing.
- The exit sign lights only its square, and its lettering turns about it.

## Decisions and trade-offs

- A floor has one entrance, so the settings belong to the floor's `start` and move with it. They are off on existing floors.
- The question on walking back onto the entrance is the game's own dialog; a scene can now ask one and be told the answer.
- OUT squares keep their sign, always lit and swinging.
- With the light held to one square, `lightRadius` came down from 2 to 1.1 so the square is tinted rather than solid red.

## Verification

The solution built with no errors and the 358 tests passed. One card-match test failed on the first run and passed on the next three. The editor and the sign were checked in offscreen pictures with simulated clicks, and the return question was checked by calling the scene's move. The dialog on screen, the Delete key and the motion of the glow and sign in the running game were not checked by hand.
