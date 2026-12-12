<!-- 261211_code -->
<!-- 261211_documentation -->

# Dungine: Version 0.3.2 release notes

The story is in the making-of ([0.3.2](../making-of/0.3.2/README.md), and [0.3.1](../making-of/0.3.1/README.md) for the iteration before it); the list of changes is in the [changelog](../CHANGELOG.md). The previous version's notes are in [0.3.1](rn0.3.1.md).

## Version 0.3.2.0 (closed 2026-12-11)

Opened and closed on 2026-12-11. The title screen reads "Dungine v0.3.2" and the title bar "Dungine 0.3.2". The build had no warnings and all 466 tests passed on 2026-12-11. Most of the new look and motion has been checked in pictures drawn off screen, not in the running game; see [Known issues](../KNOWN-ISSUES.md).

### The story and the intro

- The Shovelchick Games wording in the startup intro fades to a darker, burnt orange ([chapter 016](../making-of/0.3.2/016-darker-intro-orange.md)).
- The retired Dungine splash scene is gone from the game ([chapter 019](../making-of/0.3.2/019-paths-follow-the-new-layout.md)).

### The dungeon

- The torches are drawn with layered flames that sway out of step, with a glowing rim, and they flicker on their own timing. The light they throw on nearby walls flickers with them ([chapters 003](../making-of/0.3.2/003-torch-flame.md), [008](../making-of/0.3.2/008-torch-flicker.md) and [021](../making-of/0.3.2/021-torch-light-and-rates-tuned.md)).
- The light is warmer, amber-orange firelight ([chapter 021](../making-of/0.3.2/021-torch-light-and-rates-tuned.md)).
- The arched door is no longer drawn or offered; floors that name it show the oak door ([chapter 002](../making-of/0.3.2/002-retiring-the-arched-door.md)).
- The oak and steel doors fill more of the wall, and are redrawn as double doors with a wooden and a steel frame. There are six versions of each, single, mirrored, double, and each with a keyhole ([chapters 004](../making-of/0.3.2/004-wider-doors.md) to [007](../making-of/0.3.2/007-door-letters.md)).
- A door swings open before the party steps through it, inward or outward as the map editor says, and a door that has swung open stays open for the rest of the visit to the floor ([chapters 010](../making-of/0.3.2/010-swinging-doors.md) and [013](../making-of/0.3.2/013-doors-stay-open.md)).
- The two leaves of an open double door in a side wall are drawn in the right order, so the near one is no longer covered by the far one ([chapter 015](../making-of/0.3.2/015-open-door-leaf-order.md)).
- Steps and turns glide between squares and swing between facings in Classic +, Modern ([chapter 011](../making-of/0.3.2/011-smooth-movement.md)).
- A Map button and a Messages button in the view's upper corners show a transparent overlay: the map, and a short list of what has happened ([chapter 009](../making-of/0.3.2/009-map-and-message-overlays.md)).
- A turn that changes the picture at its very last column no longer crashes the game ([chapter 011](../making-of/0.3.2/011-smooth-movement.md)).

### Options

- An Options button at the bottom of the dungeon's left column opens a window with a graphics slider: Classic, Classic + and Modern. Classic is the default and runs at 1 frame a second, with the torches in step; Classic + runs at 12 and Modern at 60. The choice is remembered ([chapters 012](../making-of/0.3.2/012-options-window.md), [014](../making-of/0.3.2/014-graphics-style-slider.md) and [021](../making-of/0.3.2/021-torch-light-and-rates-tuned.md)).

### Data and files

- The game's data is split into two folders. `Engine.pak/` holds what every game of a genre shares, and `NonameWorld.cart/` holds this game's own data. The cart is laid over the engine at build time ([chapters 018](../making-of/0.3.2/018-engine-pak-folder.md) to [020](../making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
- The voices are in one file per speaker: `Dudeburg-Voice.json`, `CharacterVoice.json` and `MobVoice.json` ([chapter 017](../making-of/0.3.2/017-voices-split-by-speaker.md)).
- The pronunciations are layered: the engine's common words, then the cart's own ([chapter 020](../making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
- The game's floor settings and its flow after the intros are in the cart ([chapter 020](../making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
- Nothing the player sees or hears changed in the code review that ended the version ([chapters 022](../making-of/0.3.2/022-code-review-audio.md) to [030](../making-of/0.3.2/030-code-review-tests.md)). The code is tidier: `Settings.cs` is split by area, the map editor is split into parts, repeated code is written once, unused code is gone, and every type and member has XML documentation, which the build now checks ([chapter 031](../making-of/0.3.2/031-documentation-checked-on-every-build.md)).
- Preferences are kept in a `Dungine` folder. Preferences saved by earlier builds are not read; copy `preferences.json` across to keep them ([chapter 020](../making-of/0.3.2/020-game-data-moves-to-the-cart.md)).
