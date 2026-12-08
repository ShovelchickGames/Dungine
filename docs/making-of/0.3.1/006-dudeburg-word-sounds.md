<!-- 261208_code -->
<!-- 261208_documentation -->

# 006 · Fixing words in the Dudeburg opening

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio

## The goal

The owner listed nine phrases from the first part of the intro to refine: “rolling green hills”, “unremarkable”, “that even the royal cartographers”, “market square”, “farmers trade vegetables”, “occasional broken plough”, “village children”, “chasing chickens” and “narrow lanes”. We read this as how the narrator says them, so the story's text is unchanged.

## What we did

Most had words that the spelling rules sounded out wrongly: “lanes” came out as “lan-ez”, “village” as “vill-age” with a long A, and “narrow” rhymed with “now”. `Game/Pronunciations.json` gained entries for rolling, hills, even, royal, market, square, farmers, vegetables, broken, village, children, chasing, chickens, narrow and lanes.

## Decisions and trade-offs

- **Decision:** the new entries drop the R after a vowel (“market”, “farmers”, “square”), like the narrator's earlier entries such as “cartographers”.
- **Decision:** “unremarkable” already had the right sounds, so only its last syllable was shortened. “plough” now uses the same vowel as “down”.

## Verification

The solution built with zero warnings and errors and all 366 tests passed. The sounds chosen for each phrase were printed before and after, and both versions were rendered to audio. Nobody has judged them by ear yet.

## What's next

The owner listens. The rest of the story has not been checked word by word.
