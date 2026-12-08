<!-- 261208_code -->
<!-- 261208_documentation -->

# 028: Pick, then place

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** map editor, intro, data, docs

## The goal

The owner asked for a "+" box that chooses above or below and the new floor's size; 5-pixel black lines parting the grid's numbers from the columns; options that are always visible; editing either square first or icon first; the visible two-way door's sides and style in the right column; and a ponytail click that goes on to "Powered by Dungine".

## What we did

- `EditorTool` (in `Rules/`) holds the picked option and puts it on a square, so it is tested without a screen.
- The insert box has two tick boxes, a width and height with triangles that repeat while held, and ADD FLOOR and CANCEL. `FloorLibrary.Insert` takes the size.
- The door options show a tick box for each side, a line and the one door style.
- A new `next` hotspot action slides to the next startup image.

## Decisions and trade-offs

- **Decision:** a picked option stays picked, so it can go on many squares; the icon again or Esc puts it away.
- **Decision:** a picked option takes itself off a square that has it, except a message or comment, which is kept so its words are not lost.
- **Decision:** the insert box starts at BELOW and 32 by 32, as "+" did before; a floor can be as small as 1 by 1.
- **Decision:** the left column's side tick boxes stay; the right column's show the same thing. Only the visible two-way door has right-column options, as asked.

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors and `dotnet test src/Dungine.slnx` passed all 343 tests. The editor was driven offscreen from a copy of the data (picking options, placing them, filling in the insert box) and the pictures were looked at; the ponytail click was driven the same way and showed the second image.

## What's next

More door styles, which the owner has said will come.
