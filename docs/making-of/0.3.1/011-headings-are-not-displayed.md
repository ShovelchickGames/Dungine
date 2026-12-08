<!-- 261208_code -->
<!-- 261208_documentation -->

# 011 · Headings are not displayed

- **Date** 2026-12-08
- **Status** Done
- **Area** Presentation and conventions

## The goal

After [chapter 010](010-headings-are-not-narrated.md), the owner said that headings should not be displayed either.

## What we did

The “One” and “Two” labels above the intro's columns are gone, and the series conventions now say headings are neither spoken nor displayed.

## Decisions and trade-offs

- **Decision:** the “Dudeburg” title stays. It is the screen's own title, set in `Game/Intro/Intro.json`, not a heading from the narrated file.

## Verification

The solution built with zero warnings and errors and all 368 tests passed. The first column was drawn offscreen and had no label. The scroll was not watched moving.

## What's next

The owner plays the intro.
