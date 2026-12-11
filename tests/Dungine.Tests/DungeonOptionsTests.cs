// 261211_code
// 261211_documentation

using Dungine.Data;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests for the dungeon's Options: the remembered smooth movement choice.</summary>
public class DungeonOptionsTests
{
    [Fact]
    public void SmoothMovementIsUnchosenUntilThePlayerChoosesAndThenIsRemembered()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dungine-options-{Guid.NewGuid():N}", "preferences.json");
        try
        {
            Assert.Null(PlayerPreferences.LoadAll(path).SmoothMovement);

            PlayerPreferences preferences = PlayerPreferences.LoadAll(path);
            preferences.SmoothMovement = true;
            preferences.Save();
            Assert.True(PlayerPreferences.LoadAll(path).SmoothMovement);

            preferences.SmoothMovement = false;
            preferences.Save();
            Assert.False(PlayerPreferences.LoadAll(path).SmoothMovement);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public void ThePlayersChoiceDoesNotLoseTheOtherPreferences()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dungine-options-{Guid.NewGuid():N}", "preferences.json");
        try
        {
            PlayerPreferences preferences = PlayerPreferences.Load(path, 3);
            preferences.AutoAdvancePhase[1] = true;
            preferences.MapEditorTutorialOffered = true;
            preferences.Save();

            PlayerPreferences again = PlayerPreferences.LoadAll(path);
            again.SmoothMovement = true;
            again.Save();

            PlayerPreferences last = PlayerPreferences.LoadAll(path);
            Assert.Equal([false, true, false], last.AutoAdvancePhase);
            Assert.True(last.MapEditorTutorialOffered);
            Assert.True(last.SmoothMovement);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }
}
