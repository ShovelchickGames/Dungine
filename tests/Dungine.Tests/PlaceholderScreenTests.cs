// 261208_code
// 261208_documentation

using Dungine.Data;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the Dudeburg intro, the dungeon intro placeholder and the well that leads to it.</summary>
public class PlaceholderScreenTests
{
    /// <summary>The well intro has its words and continue button in data, and its font exists.</summary>
    [Fact]
    public void PlaceholderHasItsWordsAndAContinueButton()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        PlaceholderSettings settings = data.Load<PlaceholderSettings>("Game/DungeonIntro/DungeonIntro.json");

        Assert.Equal("DUNGEON INTRO PLACEHOLDER", settings.Message);
        Assert.Equal("[CONTINUE]", settings.ButtonText);
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "AppData", settings.Font)));
    }

    /// <summary>The game reads both story sections in the order the narrator delivers them.</summary>
    [Fact]
    public void DudeburgIntroLoadsBothChapters()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "AppData", "DungeonCrawler", "Town", "Intro", "Narrator.md");

        string[] chapters = DudeburgIntroScene.ReadChapters(path);

        Assert.Collection(chapters,
            one => Assert.StartsWith("Nestled among", one),
            two => Assert.StartsWith("That all changed", two));
    }

    /// <summary>The town has a well to click, inside its artwork, and the intro sits between the title and the town.</summary>
    [Fact]
    public void TownHasAWellAndTheFlowHasAnIntro()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        TownSettings town = data.Load<TownSettings>("Game/Town/Town.json");
        FlowSettings flow = data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");

        ButtonBox well = Assert.IsType<ButtonBox>(town.Well);
        Assert.True(well.Width > 0 && well.Height > 0 && well.X >= 0 && well.Y >= 0);
        Assert.Equal([SceneId.StudioLogo, SceneId.Title, SceneId.Intro, SceneId.Town], flow.Scenes);
    }
}
