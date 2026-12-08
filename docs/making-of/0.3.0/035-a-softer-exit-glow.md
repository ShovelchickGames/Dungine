<!-- 261208_code -->
<!-- 261208_documentation -->

# 035: A softer exit glow

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** Dungeon rendering

## The goal

The owner described the exit sign's light: mostly the sign itself, a slight glow on any walls and the ceiling, none on the floor.

## What we did

A lit sign now has a soft red halo around it. The walls and ceiling of its square take a faint tint (`surfaceGlow`), and the floor takes none. A sign that is not lit has neither.

## Decisions and trade-offs

The halo's size is kept inside the sign's square. Its strength (`haloStrength`) and the tint are settings.

## Verification

The solution built with no warnings, the tests passed, and a walled square with a lit sign was checked in an offscreen picture.
