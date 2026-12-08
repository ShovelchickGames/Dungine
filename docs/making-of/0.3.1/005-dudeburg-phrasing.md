<!-- 261208_code -->
<!-- 261208_documentation -->

# 005 · Smoother phrasing for the Dudeburg narrator

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio

## The goal

Make the narrator sound like someone reading a story aloud.

## What we did

The narrator now connects voiced sounds across word boundaries and eases pitch up and down over a phrase. Unstressed vowels are quieter and lighter. The dictionary adds pronunciations for several words in the story, including “plough,” “rhythm” and “cartographers.” The intro still times each column from its generated audio.

## Verification

The solution built with zero warnings and errors. Both chapters and the mode announcements rendered to non-silent audio. The chapters ran for 53.24 and 55.06 seconds. An in-game listening check is still needed to judge the naturalness of the delivery.

The phrase “thatched cottages” received its own pronunciation entries. A focused check verified the initial TH and final T in “thatched,” the voiced J in “cottages,” and successful audio generation for the phrase and both chapters.
