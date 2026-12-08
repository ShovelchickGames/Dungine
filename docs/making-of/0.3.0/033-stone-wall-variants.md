<!-- 261208_code -->
<!-- 261208_documentation -->

# 033: Four stone wall textures

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Dungeon art, map saves, rendering

## The goal

Give the dungeon more varied masonry while keeping the same wall appearance every time a floor is played.

## What we did

Made four matching textures in the same rough gray stone and moss style. Variant A uses the original wall interior. The three new layouts share A's course heights and edge pixels. The crawler uses the saved texture on both faces of each wall edge.

## Decisions and trade-offs

- The floor map stores the variant directly on each shared wall edge using A through D. Saving assigns a random variant only to unstyled wall edges. Removing a wall and placing a new one leaves that new wall eligible for an assignment.
- The shipped floors received their initial variants. Older floors can still use the original wall character and display A until they are saved with assigned styles.

## Verification

The solution built cleanly and all 359 xUnit tests passed in-process. Pixel comparisons confirmed matching horizontal and vertical borders for all sixteen ordered texture pairings. The shipped floor maps were compared before and after assignment to verify that only wall styles changed. The textures were checked in a tiled preview. Live game rendering was not verified.
