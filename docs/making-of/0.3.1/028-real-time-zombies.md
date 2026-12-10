<!-- 261209_code -->
<!-- 261209_documentation -->

# 028 · Real-time zombies

- **Date** 2026-12-09
- **Status** Done
- **Area** Dungeon rendering

## The goal

Generate and animate the zombies in real time throughout their emergence.

## What we did

The game draws the zombies as shaded triangles and updates the pose each frame. The shoulders rock as the zombies pull themselves up, the elbows bend as their hands brace against the ground, and the fingers curl as they reach toward the party. The head tilts and the jaw opens. The ground clips the body at the opening, and the dirt settles around it.

## Decisions and trade-offs

The new figures use a stylized, angular look. They retain the three-to-four zombie count and the staggered entrances. The original artwork remains available as project assets.

## Verification

The solution built without warnings. Forty-seven focused checks and 256 seeded encounter layouts passed. Five poses were generated from the new geometry and reviewed as stills. The complete sequence was not reviewed in a running game.
