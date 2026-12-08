<!-- 261208_code -->
<!-- 261208_documentation -->

# 030: Drag, paint, clear and quit

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Map editor, window handling

## The goal

Move the zoomed grid by dragging with the right button, paint darkness by dragging, clear a square with Delete after a question, show each door style as a picture button, and let macOS's "Quit Dungine" exit.

## What we did

- A right-button drag that starts on the grid moves the view with the pointer.
- Darkness, picked as a tool, follows a left-button drag. The options that paint are listed in `paintOptions`.
- Delete or Backspace on a selected square asks, then empties it.
- The door style picture buttons already existed (chapter 029); they now share the right column's width.
- A quit request on macOS that does not follow a window close is no longer held back.

## Decisions and trade-offs

- The grid moves a whole square at a time, so it stays aligned with its row and column numbers.
- A drag that starts on a dark square erases, matching what a click there does. Squares between two pointer positions are filled, so a fast drag leaves no gaps.
- Clearing opens the walls on the square's sides but keeps the floor's outer wall, walls beside inaccessible squares and the entrance, which every floor needs.
- The Quit item was read as "it should exit without asking". It now does so even with unsaved floor edits. The window's Close button still asks.

## Verification

The solution built with no warnings and the 353 tests passed. Painting, dragging, the Delete question and the door buttons were checked in offscreen pictures with simulated mouse input. A macOS terminate request on the title screen exited the running game. The Delete key itself and the window's Close button were not pressed by hand.
