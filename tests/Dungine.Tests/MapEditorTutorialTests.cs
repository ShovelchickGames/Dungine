// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the map editor's tutorial: its pages, its animations and the memory that it was offered.</summary>
public class MapEditorTutorialTests
{
    private const string File = "Genre/DungeonCrawler/MapEditor/Tutorial.json";
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    private static TutorialStep Move(double at, double x, double y) => new(at, "move", x, y);

    /// <summary>The shipped tutorial loads and passes its own checks, with every page pointing at a part of the editor that exists.</summary>
    [Fact]
    public void TheShippedTutorialIsValid()
    {
        using var data = new GameData(AppData);
        TutorialSettings settings = data.Load<TutorialSettings>(File).Validate(File);
        Assert.True(settings.Pages.Length >= 20);
        Assert.All(settings.Pages, page => Assert.Contains(page.Anchor, TutorialSettings.Anchors));
    }

    /// <summary>An animation with a step the editor does not know is refused, naming the file and the page.</summary>
    [Fact]
    public void AnUnknownStepIsRefused()
    {
        var demo = new TutorialDemo(4, 3, 5, [new TutorialStep(1, "dance")]);
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => demo.Validate("Tutorial.json", "welcome"));
        Assert.Contains("Tutorial.json", error.Message);
        Assert.Contains("welcome", error.Message);
    }

    /// <summary>A step out of time order, or past the end of the loop, is refused.</summary>
    [Fact]
    public void StepsMustBeInTimeOrderWithinTheLoop()
    {
        Assert.Throws<InvalidDataException>(() => new TutorialDemo(4, 3, 5, [Move(2, 0, 0), Move(1, 1, 1)]).Validate("f", "p"));
        Assert.Throws<InvalidDataException>(() => new TutorialDemo(4, 3, 5, [Move(6, 0, 0)]).Validate("f", "p"));
    }

    /// <summary>The pointer waits at the first place, eases to the next and waits at the last.</summary>
    [Fact]
    public void ThePointerEasesBetweenItsMoves()
    {
        TutorialStep[] moves = [Move(1, 0, 0), Move(3, 4, 2)];
        Assert.Equal(Vector2.Zero, TutorialDemoState.PointerAt(moves, 0));
        Assert.Equal(new Vector2(2, 1), TutorialDemoState.PointerAt(moves, 2));
        Assert.Equal(new Vector2(4, 2), TutorialDemoState.PointerAt(moves, 9));
    }

    /// <summary>Steps apply from the start of the loop, so a fill shows from its moment until the loop wraps, and a clear removes it.</summary>
    [Fact]
    public void StepsApplyInOrderAndTheLoopWraps()
    {
        var demo = new TutorialDemo(4, 3, 4,
        [
            new TutorialStep(1, "fill", 1.5, 1.2, Color: Color.Red),
            new TutorialStep(2, "label", Text: "HELLO"),
            new TutorialStep(3, "clear"),
        ], "PAINT");
        Assert.Empty(TutorialDemoState.At(demo, 0.5, 0.5).Cells);
        TutorialDemoState middle = TutorialDemoState.At(demo, 2.5, 0.5);
        Assert.Equal(Color.Red, middle.Cells[(1, 1)]);
        Assert.Equal("HELLO", middle.Label);
        Assert.Equal("PAINT", middle.Tool);
        Assert.Empty(TutorialDemoState.At(demo, 3.5, 0.5).Cells);
        Assert.Empty(TutorialDemoState.At(demo, 4.5, 0.5).Cells);
    }

    /// <summary>A wizard turns through its pages, and leaving after the last one closes it.</summary>
    [Fact]
    public void TheWizardTurnsPagesAndClosesAfterTheLast()
    {
        using var data = new GameData(AppData);
        TutorialSettings settings = data.Load<TutorialSettings>(File).Validate(File);
        var tutorial = new MapEditorTutorial(settings);
        Assert.False(tutorial.IsActive);
        tutorial.Offer();
        Assert.True(tutorial.IsActive);
        tutorial.Open();
        tutorial.Turn(-1);
        Assert.Equal(0, tutorial.Page);
        for (int i = 1; i < settings.Pages.Length; i++)
            tutorial.Turn(1);
        Assert.Equal(settings.Pages.Length - 1, tutorial.Page);
        tutorial.Turn(1);
        Assert.False(tutorial.IsActive);
    }

    /// <summary>That the tutorial was offered is remembered with the other preferences and does not cost the phase-strip choices.</summary>
    [Fact]
    public void TheOfferIsRememberedBesideTheOtherPreferences()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dungine-prefs-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "preferences.json");
        try
        {
            PlayerPreferences board = PlayerPreferences.Load(path, 3);
            board.AutoAdvancePhase[1] = true;
            board.Save();
            Assert.False(PlayerPreferences.LoadAll(path).MapEditorTutorialOffered);

            PlayerPreferences editor = PlayerPreferences.LoadAll(path);
            editor.MapEditorTutorialOffered = true;
            editor.Save();

            Assert.True(PlayerPreferences.LoadAll(path).MapEditorTutorialOffered);
            Assert.Equal([false, true, false], PlayerPreferences.Load(path, 3).AutoAdvancePhase);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }
}
