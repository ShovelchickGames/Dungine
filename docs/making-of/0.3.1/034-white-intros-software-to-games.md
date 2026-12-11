<!-- 261211_code -->
<!-- 261211_documentation -->

# 034 · White intros, and Shovelchick Software becomes Shovelchick Games

One ask, two parts: the Shovelchick Games and "Powered by Dungine" intro images now sit on white instead of cream, and the Shovelchick intro plays a short animation.

- **Date:** 2026-12-11
- **Status:** Done; checked in rendered frames, not yet on screen by the owner
- **Area:** content, rendering

## The goal

Make both intro backgrounds white. Then have the Shovelchick image appear reading "Shovelchick Software"; 1.5 seconds later the image and text turn orange over 1 second while "Software" morphs into "Games" and the line shifts right to stay centred; then hold for 1.5 seconds.

## What we did

- Both pictures had the cream baked into their pixels, so a background setting alone could not whiten them. `PoweredByDungine.png` was scaled channel by channel so its cream border became white (the artwork is otherwise unchanged); `StudioLogo.json` also sets `backgroundColor` to white.
- The Shovelchick picture was whitened the same way and its lettering painted out. It is now `ShovelchickGames-Figure.png` (the old `ShovelchickGames-Logo.png` is gone), and the name is drawn in code with the game's UI font.
- `StudioLogoScene` turns that picture into a mask at load so the drawing can be tinted any colour. Each letter of the old and new wording shares a slot; the slot width and the letters' opacity mix between the two, so the extra letters of "Software" shrink away and the line stays centred. Eased in and out.
- All timing and colours are data: a new `wordmark` block in `StudioLogo.json` (text, size, position, start 1.5 s, transition 1 s, hold 1.5 s, orange `#D9640B`). That image's hold is therefore 4 seconds; the others keep `holdSeconds`.

## Follow-up: a darker orange and a narrower dungeon base

The owner asked for a darker orange, so the final colour went from `#F28C1E` to `#D9640B`. They also asked for the dungeon image on the Dungine screen to be less wide at the bottom. `PoweredByDungine.png` now fades to white outside a window that narrows from about 1520 to 960 pixels wide over its lower third (the picture is 1670 wide), so the spread of rubble, water and vines tapers in; the arch, creatures, torches and lettering are untouched. The owner then asked for the arch itself to be a little less wide at the bottom. I tried squeezing the picture toward its centre (88% of the width at the base), and the owner asked me to revert it, so the picture is back to the fade version.

## Decisions and trade-offs

- **Decision:** "the image/text transitions to orange" is read as the figure and the text both turning orange on the white background.
- **Decision:** the name is now the UI font (Emberkeep Sans Bold), not the old serif lettering, because the morph needs live text.
- **Decision:** the "Dungine" intro is the "Powered by Dungine" image in the start-up flow. The separate animated Dungine splash (black bars) is not in the flow and was left alone.

## Verification

The solution builds with no warnings and all 394 tests pass. Frames at 0.5, 1.6, 1.9, 2.2, 2.55, 3.2, 4.4, 5.3 and 6.5 seconds were rendered and looked at. The slide between the two images is unchanged. The game was started for the owner to watch; it has not been checked by the owner yet.

## What's next

The owner's check, especially the colour of the orange and the font.
