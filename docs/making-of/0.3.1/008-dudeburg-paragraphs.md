<!-- 261208_code -->
<!-- 261208_documentation -->

# 008 · Paragraphs in the intro

- **Date** 2026-12-08
- **Status** Done
- **Area** Presentation and audio

## The goal

The owner asked for the text and the narration to follow the paragraph breaks in `Narrator.md`, which the intro had been running together.

## What we did

A blank line in `Narrator.md` now ends a paragraph. The scroll leaves an empty line between paragraphs, and the narrator shapes each paragraph on its own and waits a further 0.6 seconds between them (`paragraphPauseSeconds` in `Game/Intro/Intro.json`).

## Pictures and attachments

![The first column of the intro with a space between two paragraphs](assets/008-dudeburg-paragraphs/section-one.png)

## Verification

The solution built with zero warnings and errors and all 368 tests passed. The screen was drawn offscreen and looked at. The two sections rendered to 51.00 and 53.21 seconds. Nobody has watched the scroll move or judged the pauses by ear.

## What's next

The owner plays the intro.
