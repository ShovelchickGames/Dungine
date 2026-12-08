// 261208_code
// 261208_documentation

using Dungine.Audio;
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

    /// <summary>Blank lines part paragraphs, and no heading is part of the story.</summary>
    [Fact]
    public void DudeburgIntroKeepsParagraphBreaks()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "# Title\n\n## One\n\nFirst  line\nstill first.\n\n\nSecond.\n\n### An aside\n\n## Notes\n\n## Two\n\n# Another title\nThird.");

            string[] chapters = DudeburgIntroScene.ReadChapters(path);

            Assert.Equal(["First line still first.\nSecond.", "Third."], chapters);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The narrator's words replace the game's for the intro only.</summary>
    [Fact]
    public void NarratorPronunciationsAreLaidOverTheGameDictionary()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));

        Lexicon lexicon = DudeburgIntroScene.LoadLexicon(data, "Game/Intro/Pronunciations.json");

        Assert.True(lexicon.TryFind("harvest", out PronouncedSound[] harvest));
        Assert.Contains(harvest, sound => sound.Phoneme == Phoneme.R);
        Assert.True(lexicon.TryFind("dudeburg", out _));
        Assert.True(lexicon.TryFind("always", out PronouncedSound[] always));
        Assert.Equal(Phoneme.AA, always[0].Phoneme);
    }

    /// <summary>The second half of a two-part vowel is a short slide, not a vowel of its own.</summary>
    [Fact]
    public void NarratedTwoPartVowelsAreOneShortSyllable()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        VoiceSettings voices = data.Load<VoiceSettings>("Game/Voices.json").Validate("Game/Voices.json");
        VoiceProfile narrator = voices.Find("DudeburgNarrator", "Game/Voices.json");
        int Length(string sounds) => DudeburgIntroScene.RenderNarration("day", narrator, voices,
            Lexicon.From(new Dictionary<string, string> { ["day"] = sounds }, "test"), 0).Length;

        Assert.True(Length("D EH IY") < Length("D EH EH"));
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
