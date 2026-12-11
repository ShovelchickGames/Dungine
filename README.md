<div align="center">

  <h1>Dungine</h1>

  <h4>Dungine v0.3.2</h4>

</div>

---

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>



---

# Dungine

Dungine is a game from Shovelchick Games, grown from *The Vampire and his Dog*, game 8 in its series, and built on the engine and content of *TheLight* 0.1.0.0. Its story is set in Vielloom, where the Everwoven are the main characters, and it spans many genres. It is a C# .NET 11 [MonoGame](https://monogame.net/) game.

## Status

Dungine 0.3.2 (version 0.3.2.0) opened on 2026-12-11, after 0.3.1 closed that day; 0.3.1 opened on 2026-12-08, and the iteration before it closed as 0.2.3.0 on 2026-12-07. The game does not have its own story or characters yet: it runs on *TheLight*'s engine and content, plus the first game style, a dungeon crawler, with the tools to make its floors.

What is new in this game:

- **The dungeon crawler.** The town's well leads to a first-person, grid-based dungeon (floors can be up to 32×32) with textured stone walls, three door styles, one-way doors, locked doors and keys, teleporters, stairs, an entrance and exits with a swinging EXIT sign, wooden signs and flickering torches. Zombies and skeletons rise from the dirt before a fight, and stepping onto a combat square opens the card game, then returns you to the dungeon. Seven floors are in the repository.
- **The Dungeon Crawler Map Editor**, in Design Mode (click the left torch on the Powered by Dungine startup screen): click the upper-left corner of the dungeon view to open it. It edits floors up to 32×32, floors 1 to 99, with a palette of floor, ceiling, wall and object tiles, six tools, undo and redo, an inspector for each square's objects, a tab for each floor, a 24-page tutorial and one SAVE for every changed floor.
- **Title screen buttons:** NEW GAME, LOAD GAME, SETTINGS and QUIT. New Game plays a narrated story of Dudeburg and then opens the town; Load Game and Settings are placeholders. Quit, Esc and the window's Close button ask before leaving.
- **Count Vorhees is the player,** purple and white, with a 40-card Purple and White deck.

What it carries from *TheLight*:

- **The Shovelchick Games logo, then "Powered by Dungine"**, then the title screen, which shows "Dungine v0.3.2" centred in the standard UI font, with the menu buttons below it in the same font.
- **The card game:** Magic-style combat, the twelve keywords, the card sets in `NonameWorld.cart/Genre/CardBattle/Set/` and Shards. During a match, Esc and Close ask whether to forfeit. A match starts from a combat square in the dungeon.
- **Speaking characters** with no recorded speech: the babble and formant voice engines in `src/Audio`, with voices in `NonameWorld.cart/Audio/Voice` (`Dudeburg-Voice.json`, `CharacterVoice.json`, `MobVoice.json`), and a hand-tuned arena announcer, which calls out debug and design modes, in `Engine.pak/Game/Audio/Voice/CheatCode.json`.
- **TheLight's town**, as a placeholder: the Dudeburg story leads to it. Whether this game keeps it is open.

## Build and run from source

You need the .NET SDK 11.0.100 or a later 11.0 feature band (`global.json`). Run these from the repository root.

```bash
dotnet build src/Dungine.slnx
dotnet test src/Dungine.slnx
dotnet run --project src/Dungine.csproj
```

On 2026-12-11 the build had no warnings and all 423 tests passed (on macOS arm64); see the [making-of](docs/making-of/README.md) for the story. `dotnet publish` makes a self-contained executable with `AppData.pak` beside it; choose the platform with `-r win-x64`, `-r osx-arm64` or `-r osx-x64`.

## Where things are

| Path | What it holds |
| --- | --- |
| `src/` | The engine (C#, MonoGame) and, beside it, `Engine.pak/` (data every game of a genre shares) and `NonameWorld.cart/` (this game's own data), everything that defines the game as data. See the [Engine.pak guide](Engine.pak/README.md) and the [NonameWorld.cart guide](NonameWorld.cart/README.md). |
| `tests/Dungine.Tests/` | The test project. |
| `tools/` | Scripts that generate art and the program that packs images for publishing. |
| `docs/` | Everything people read: the [manual](docs/man/README.md), the [making-of](docs/making-of/README.md) diary and release notes. |
| `.github/agents/` | Instructions for AI coding tools, starting with [AGENTS.md](AGENTS.md). |

## Documentation

- [Manual](docs/man/README.md)
- [Changelog](docs/CHANGELOG.md) and release notes for [0.3.2](docs/rn/rn0.3.2.md), [0.3.1](docs/rn/rn0.3.1.md), [0.3.0](docs/rn/rn0.3.0.md) and [0.2](docs/rn/rn0.2.md)
- [Roadmap](docs/ROADMAP.md), [Known issues](docs/KNOWN-ISSUES.md), [FAQ](docs/FAQ.md) and [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Making-of](docs/making-of/README.md)
- [Notices](docs/NOTICES.md) and the [Apache 2.0 license](LICENSE)
