<!-- 261208_code -->
<!-- 261208_documentation -->

# 037: Localized exit reflections

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Dungeon lighting

## The goal

Keep the red spill close to the EXIT lamp and let it move with the swing.

## What we did

Small, soft patches appear on nearby walls at bulb height and on the ceiling directly above the bulb. They follow the cylinder's pendulum motion. Wall patches brighten slightly as the bulb swings toward them. The reflections stay in the sign's square and appear only when it is lit.

## Verification

The solution built and the automated suite checked that lit signs project the patches, unlit signs leave them absent, and swinging changes their positions. Live rendering was not checked.
