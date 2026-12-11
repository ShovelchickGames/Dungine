// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests for the dungeon's Options: the remembered smooth movement choice.</summary>
public class DungeonOptionsTests
{
    [Fact]
    public void TheDungeonStyleIsUnchosenUntilThePlayerChoosesAndThenIsRemembered()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dungine-options-{Guid.NewGuid():N}", "preferences.json");
        try
        {
            Assert.Null(PlayerPreferences.LoadAll(path).DungeonStyle);

            PlayerPreferences preferences = PlayerPreferences.LoadAll(path);
            preferences.DungeonStyle = "Modern";
            preferences.Save();
            Assert.Equal("Modern", PlayerPreferences.LoadAll(path).DungeonStyle);

            preferences.DungeonStyle = "Classic";
            preferences.Save();
            Assert.Equal("Classic", PlayerPreferences.LoadAll(path).DungeonStyle);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public void ThePlayersStyleDoesNotLoseTheOtherPreferences()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dungine-options-{Guid.NewGuid():N}", "preferences.json");
        try
        {
            PlayerPreferences preferences = PlayerPreferences.Load(path, 3);
            preferences.AutoAdvancePhase[1] = true;
            preferences.MapEditorTutorialOffered = true;
            preferences.Save();

            PlayerPreferences again = PlayerPreferences.LoadAll(path);
            again.DungeonStyle = "Classic +";
            again.Save();

            PlayerPreferences last = PlayerPreferences.LoadAll(path);
            Assert.Equal([false, true, false], last.AutoAdvancePhase);
            Assert.True(last.MapEditorTutorialOffered);
            Assert.Equal("Classic +", last.DungeonStyle);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public void TheShippedStylesAreClassicClassicPlusAndModern()
    {
        using var data = new GameData(AppDataFolder.Locate());
        const string file = DungeonScene.SettingsFile;
        DungeonOptionsSettings options = data.Load<DungeonSettings>(file).Validate(file).Overlays.Options;

        Assert.Equal(["Classic", "Classic +", "Modern"], options.Styles.Select(style => style.Name));
        Assert.Equal([3, 15, 60], options.Styles.Select(style => style.FramesPerSecond));
        Assert.Equal([false, true, true], options.Styles.Select(style => style.Smooth));
        Assert.True(options.Styles[0].SyncTorches);
        Assert.False(options.Styles[1].SyncTorches);
    }

    [Fact]
    public void AStyleIsFoundByNameAndAnUnknownNameGetsTheDefault()
    {
        using var data = new GameData(AppDataFolder.Locate());
        DungeonOptionsSettings options = data.Load<DungeonSettings>(DungeonScene.SettingsFile).Overlays.Options;

        Assert.Equal("Modern", options.StyleNamed("Modern").Name);
        Assert.Equal(options.DefaultStyle, options.StyleNamed("Gone").Name);
        Assert.Equal(options.DefaultStyle, options.StyleNamed(null).Name);
    }
}
