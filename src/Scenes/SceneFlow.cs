using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Makes the screens in the order AppData/Game/Flow.json lists them.</summary>
/// <param name="device">The graphics device.</param>
/// <param name="data">The loader for AppData files.</param>
/// <param name="flow">The order of the screens.</param>
internal sealed class SceneFlow(GraphicsDevice device, GameData data, FlowSettings flow)
{
    /// <summary>Makes the first screen.</summary>
    /// <returns>The screen.</returns>
    public IScene Start() => Create(0);

    /// <summary>
    /// Makes the dungeon intro, which the town's well leads to, and after it the dungeon crawler.
    /// </summary>
    /// <returns>The screen.</returns>
    public IScene EnterDungeon()
    {
        IScene scene = new PlaceholderScene(device, data, "Genre/DungeonCrawler/Dudeburg/DungeonIntro.json", StartDungeon);
        if (flow.Questions?.GetValueOrDefault(SceneId.Town) is { } question)
            _questions.Add(scene, question);
        return scene;
    }

    /// <summary>Makes the dungeon crawler, which asks its own question (Genre/DungeonCrawler/UI/DungeonCrawlerUI.json) on Esc.</summary>
    /// <returns>The screen.</returns>
    private DungeonScene StartDungeon() => MakeDungeon(null);

    /// <summary>
    /// Makes the dungeon crawler. In Design Mode a click in its view's upper-left corner opens the Dungeon Crawler Map
    /// Editor, whose Close button makes the dungeon again where the party stood.
    /// </summary>
    /// <param name="resume">Where to pick up, or null to start at the floor's start.</param>
    /// <returns>The screen.</returns>
    private DungeonScene MakeDungeon((int Floor, DungeonPosition Position)? resume)
    {
        DungeonScene? dungeon = null;
        Func<IScene>? openEditor = data.DesignMode ? () => OpenEditor(dungeon!.Where) : null;
        dungeon = new DungeonScene(device, data, ReturnToTown, openEditor, resume);
        _questions.Add(dungeon, dungeon.Question);
        return dungeon;
    }

    /// <summary>Makes the map editor, which its Close button leaves for the dungeon at the given place.</summary>
    /// <param name="where">The floor and the place in it where the party stood.</param>
    /// <returns>The screen.</returns>
    private MapEditorScene OpenEditor((int Floor, DungeonPosition Position) where)
    {
        var editor = new MapEditorScene(device, data, () => MakeDungeon(where));
        _questions.Add(editor, editor.Question);
        return editor;
    }

    /// <summary>Makes the town again, as when the party climbs out of the dungeon.</summary>
    /// <returns>The screen.</returns>
    private TownScene ReturnToTown()
    {
        var town = new TownScene(device, data, EnterDungeon);
        if (flow.Questions?.GetValueOrDefault(SceneId.Town) is { } question)
            _questions.Add(town, question);
        return town;
    }

    /// <summary>Makes the title screen again, with the screens after it, as when a match is given up.</summary>
    /// <returns>The screen.</returns>
    public IScene ReturnToTitle() => Create(Math.Max(0, Array.IndexOf(flow.Scenes, SceneId.Title)));

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IScene, string> _questions = [];

    /// <summary>Finds the question Esc asks on a screen this flow made.</summary>
    /// <param name="scene">The screen.</param>
    /// <returns>The question's name in Game/Messages.json, or <see langword="null"/> if Esc ends the game at once.</returns>
    public string? QuestionFor(IScene scene) => _questions.TryGetValue(scene, out string? question) ? question : null;

    /// <summary>Makes a screen of the flow, noting the question Esc asks on it. Each screen is made only when the one before it finishes.</summary>
    /// <param name="index">The screen's place in the flow.</param>
    /// <returns>The screen.</returns>
    private IScene Create(int index)
    {
        IScene scene = Make(index);
        if (flow.Questions?.GetValueOrDefault(flow.Scenes[index]) is { } question)
            _questions.Add(scene, question);
        return scene;
    }

    /// <summary>Makes the screen a place in the flow names, leading on to the next place when it finishes.</summary>
    /// <param name="index">The screen's place in the flow.</param>
    /// <returns>The screen.</returns>
    /// <exception cref="InvalidDataException">The flow names a screen this game does not have.</exception>
    private IScene Make(int index)
    {
        IScene Next() => Create(index + 1);
        return flow.Scenes[index] switch
        {
            SceneId.StudioLogo => new StudioLogoScene(device, data, Next),
            SceneId.StudioIntro => new StudioIntroScene(device, data, Next),
            SceneId.Title => new TitleScene(device, data, Next),
            SceneId.Intro => new DudeburgIntroScene(device, data, Next),
            SceneId.Town => new TownScene(device, data, EnterDungeon),
            SceneId.Board => new GameBoardScene(device, data),
            _ => throw new InvalidDataException($"{FlowSettings.EngineFile} names an unknown screen: {flow.Scenes[index]}."),
        };
    }
}
