<!-- 261212_code -->
<!-- 261212_documentation -->

# 002: The particle system and torch embers

- **Date:** 2026-12-12
- **Status:** Done (waiting for the owner to see the particles move in the game)
- **Area:** rendering, engine, content, docs

## The goal

The owner wants richer special effects, and asked whether to add MonoGame.Extended for its particles and tweening. We advised against the whole package: Dungine already draws its own torches, doors, fonts and shapes, and has its own map editor, and a large dependency could hold back MonoGame and .NET upgrades and the coming split of the engine from its carts. So the engine gets a particle system of its own. Tweening waits.

The owner also named the version: its informal codename is "0.3.3: The Particle System".

## What we did

- **The particle system** is `src/Particles/ParticleEmitter.cs`. An emitter keeps its particles in one array made once, at the effect's most, and a dead particle's place is taken by the last live one, so running it makes no garbage (a test counts the bytes). It moves in fixed steps of a sixtieth of a second whatever the frame rate, and has its own small run of chance (xorshift) from a seed, so the same seed gives the same particles, and one long step ends exactly where many short ones do. Steady emission, random pops of extra particles, acceleration (hot air lifts), drag, a side-to-side wobble, a colour ramp, fades in and out and a size change are all there. `src/Particles/ParticleArt.cs` paints the soft dot every particle is drawn with, tinted by its colour.
- **The data** is a `ParticleEffect` (`src/Data/ParticleEffectSettings.cs`), read from JSON and checked: a value out of range is an error naming the file and the setting. Places and speeds are parts of the width and height of the thing the particles come from, so the same file fits a torch near or far.
- **The first effects** are the torches'. They are listed under `torchParticles` in the view's settings (`Genre/DungeonCrawler/UI/DungeonCrawlerUI.json`) and drawn in that order: `Engine.pak/Genre/DungeonCrawler/Effects/TorchFlameTips/TorchFlameTips.json`, quick upright tongues of flame (drawn `stretch` times taller than wide) that lick off the tip of the flame, and `TorchCinders/TorchCinders.json`, a few cinders that drift up. They are genre data, so they sit in `Engine.pak`; a cart can lay its own over them.
- **The owner's first look:** the first version had only embers, eleven a second with frequent pops. The owner asked for fewer cinders and more flickering flame and tips, so the cinders went down to two or three a second with rare small pops, and the flame tips were added. The owner also sent a picture of how the flame itself should look; that redraw of `TorchArt` is the next step.
- **In the dungeon** (`src/Scenes/DungeonScene.TorchParticles.cs`), each torch gets its own emitter for each effect, keyed by its seed, the first time it is seen, and starts already burning. Its particles are added to the view's triangles right after the torch's flame, placed by the four corners of the torch's picture and at its depth, so they lean with a side torch, fade into the fog with it, and are hidden by nearer walls just as the torch is. They are drawn added to what is behind them, like the torch's glow.
- **Frame-rate modes:** the particles move on when the style's frame time moves on, so they change 60 times a second in Modern, 12 in Classic +, and once a second in Classic, like the flames. In Classic, where every torch burns in step, every torch also shares one set of particles.
- **The codename** is on the title screen (`titleText` in `NonameWorld.cart/Game/Game.json`, now "Dungine v0.3.3: The Particle System"), in this folder's title and on the main making-of page. The conventions and `CLAUDE.md` now allow an informal codename there, and only there.

## Decisions and trade-offs

- **Decision:** our own particle system rather than MonoGame.Extended, for the reasons above.
- **Decision:** the particles go into the dungeon view's own triangles rather than being drawn with a SpriteBatch afterwards. Drawn afterwards they would show through a nearer wall that hides their torch. The emitter itself knows nothing of drawing: a 2D screen reads `Particles`, `ColorOf` and `SizeOf` and draws each with `SpriteBatch.Draw`.
- **Decision:** one fixed simulation step for every style, so Classic shows the same particles as Modern, only less often.
- **Decision:** an emitter that has been away for a long time only catches up its last lifetime, since every older particle would be dead anyway.

## Pictures and attachments

Four moments a quarter of a second apart in Modern, from a step back (the first version, before the owner asked for fewer cinders):

![Embers rising from a torch, four frames](assets/002-the-particle-system-and-torch-embers/torch-embers-modern.png)

Close up, in Modern and then Classic (also the first version):

![The torch close up in Modern and Classic](assets/002-the-particle-system-and-torch-embers/torch-embers-styles.png)

Close up after the owner's first look: fewer cinders, and tongues of flame licking off the tip (four moments a quarter of a second apart):

![Flame tips and fewer cinders, four frames](assets/002-the-particle-system-and-torch-embers/torch-flame-tips.png)

The title screen with the codename:

![The title screen reading Dungine v0.3.3: The Particle System](assets/002-the-particle-system-and-torch-embers/title-screen.png)

## Verification

On macOS: `dotnet build src/Dungine.slnx` had 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passed all 475 tests, 9 of them new (`ParticleEmitterTests`, `ParticleArtTests`), both before and after the owner's first look. The pictures above were drawn offscreen by the real `DungeonScene` and `TitleScene` into a render target, from a copy of AppData, with the party placed in front of Floor 1's torch. The game was not launched, so the particles have not yet been seen moving by the owner.

## What's next

Redraw the torch's flame after the owner's picture, then the owner watches the torch in the game and tunes `TorchFlameTips.json` and `TorchCinders.json`. Then more effects can use the same emitter, such as card spells on the board, and tweening when the owner asks for it.
