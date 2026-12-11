<!-- 261211_code -->
<!-- 261211_documentation -->

# 027: Code review, part 6: the town's and the intros' scenes

- **Date:** 2026-12-11
- **Status:** Done, awaiting the owner's check
- **Area:** code quality, town, intros

## The goal

The third part of the scenes' review (after [chapter 026](026-code-review-card-battle-scenes.md)) covers the town of Dudeburg (`TownScene`, its lights, lanterns, signs, foliage, bell, atmosphere and weather, and the worn wood of its signs), the screens before it (the studio logo, the studio intro, the title screen, the Dudeburg intro and the placeholder) and `SceneFlow`, which leads from one screen to the next. As before, nothing may change how the game looks, sounds or plays.

## What we did

- **The town's file is named once.** `World/Dudeburg/Town.json` was written out seven times, in the town's loader and in six error messages of its lights, atmosphere and foliage. It is now `TownSettings.File`. `SceneFlow`'s error for an unknown screen uses `FlowSettings.EngineFile` in the same way.
- **The documentation says where the files are.** `SceneFlow` named `Game/Dialog.json` (now `Game/Messages.json`) and `DungeonCrawler/UI/DungeonCrawlerUI.json` (now under `Genre/`).
- **Every member has its XML documentation.** About thirty members had a `//` comment, nothing, or a summary without its `<param>` and `<returns>` tags: `SceneFlow`'s methods, the studio logo's drawing and its ink mask, the Dudeburg intro's constructor, loaders and drawing, its `Chapter` class, the town's mist texture and the worn wood's noise.
- **New test.** `WornWoodNoiseStaysBetweenZeroAndOneAndRepeats` checks that the worn wood's hash and layered noise, which the doors' stone also uses, stay between 0 and 1 and repeat for the same place and seed.

## Decisions and trade-offs

- **Decision:** a short script now checks that every documented method has a `<param>` tag for each parameter and a `<returns>` tag when it returns something, which the compiler's own check does not do for members that are not public. It found the gaps above; it is kept outside the repository, as a reviewer's tool.
- **Decision:** the town builds its lists once, when it loads, and draws without making new ones, so nothing in it needed to change for speed.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors, and `dotnet test src/Dungine.slnx` passes 465 of 465 (464 before, plus the new test) on 2026-12-11. The game was not launched: only names of files in error messages and documentation changed.

## What's next

The last part of the scenes, the Dungeon Crawler Map Editor.
