using System.IO.Compression;
using Dungine.Data;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>Checks that the shipped AppData files load.</summary>
public class GameDataTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>Both modes start off, even if old marker files are in the AppData folder, and are turned on only in the session.</summary>
    [Fact]
    public void ModesStartOffAndIgnoreMarkerFiles()
    {
        string folder = Path.Combine(Path.GetTempPath(), "TvhdModes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "design.mode"), "");
            File.WriteAllText(Path.Combine(folder, "debug.mode"), "");
            using var data = new GameData(folder);
            Assert.False(data.DesignMode || data.DebugMode);

            data.DebugMode = true;
            Assert.True(data.DebugMode && !data.DesignMode);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A mode reports it was switched on only the first time, so it is announced once.</summary>
    [Fact]
    public void ModesAreAnnouncedOnlyWhenSwitchedOn()
    {
        using var data = new GameData(Root);
        Assert.True(data.EnableDebugMode());
        Assert.False(data.EnableDebugMode());
        Assert.True(data.DebugMode && !data.DesignMode);
        Assert.True(data.EnableDesignMode());
        Assert.False(data.EnableDesignMode());
    }

    /// <summary>Clicks map onto the image's pixels, so a hotspot is hit only inside its rectangle on the image's own screen area.</summary>
    [Fact]
    public void StudioLogoHotspotsAreFoundInImagePixels()
    {
        StudioLogoHotspot[] spots =
        [
            new(0, "skip", 100, 100, 50, 50),
            new(1, "design", 100, 100, 50, 50),
        ];
        var area = new Microsoft.Xna.Framework.Rectangle(10, 20, 500, 500);

        Assert.Equal("skip", StudioLogoScene.HotspotAt(spots, 0, area, 1000, 1000, new(10 + 60, 20 + 60)));
        Assert.Equal("design", StudioLogoScene.HotspotAt(spots, 1, area, 1000, 1000, new(10 + 60, 20 + 60)));
        Assert.Null(StudioLogoScene.HotspotAt(spots, 0, area, 1000, 1000, new(10 + 40, 20 + 60)));
        Assert.Null(StudioLogoScene.HotspotAt(spots, 0, area, 1000, 1000, new(5, 5)));
    }

    /// <summary>The input and message files are where the code names them, and they load from there.</summary>
    [Fact]
    public void InputAndMessageFilesLoadFromTheirNamedPaths()
    {
        using var data = new GameData(Root);

        Assert.Equal("Game/Input.json", InputSettings.File);
        Assert.Equal("Game/Messages.json", DialogSettings.File);
        Assert.NotNull(data.Load<InputSettings>(InputSettings.File).Quit);
        Assert.NotEmpty(data.Load<DialogSettings>(DialogSettings.File).Validate(DialogSettings.File).Dialogs);
    }

    /// <summary>Every settings file loads, and the images and sounds they name are there.</summary>
    [Fact]
    public void ShippedFilesLoadAndTheirAssetsExist()
    {
        using var data = new GameData(Root);

        data.Load<GameSettings>("Game/Game.json");
        data.Load<InputSettings>("Game/Input.json");
        FlowSettings.Load(data);
        StudioIntroSettings intro = data.Load<StudioIntroSettings>("Game/Intro/SGIntro/SGIntro.json");
        FontFile introFont = data.Load<FontFile>(intro.Ident.WordmarkFont);
        TitleSettings title = data.Load<TitleSettings>("Game/Intro/TitleScreen/TitleScreen.json");
        BoardSettings board = data.Load<BoardSettings>("Genre/CardBattle/GameBoard/GameBoard.json");
        FontFile font = data.Load<FontFile>(board.Font);
        FontFile cardFont = data.Load<FontFile>(board.CardFont);
        FontFile shardFont = data.Load<FontFile>(board.ShardFont);
        MatchSettings match = data.Load<MatchSettings>("Genre/CardBattle/Match.json");

        string[] assets =
        [
            introFont.File,
            Assert.IsType<string>(intro.Music),
            title.TitleFont,
            Assert.IsType<string>(title.AppearanceSound),
            match.Player.Portrait,
            .. match.Opponents.Select(opponent => opponent.Portrait),
            font.File,
            cardFont.File,
            shardFont.File,
            .. board.Style.Sleep.Pieces.Select(piece => piece.Image),
        ];
        Assert.All(assets, asset => Assert.True(File.Exists(Path.Combine(Root, asset)), asset));
    }

    /// <summary>A colour is read only as #RRGGBB, and a bad one is reported with its file and line.</summary>
    [Theory]
    [InlineData("#FF8000", true)]
    [InlineData("#ff8000", true)]
    [InlineData("FF8000", false)]
    [InlineData("#FF800", false)]
    [InlineData("#GG8000", false)]
    public void ColoursAreReadOnlyAsHashAndSixHexDigits(string written, bool valid)
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, "Color.json"), $$"""{ "x": 0, "y": 0, "groundY": 1, "shadow": "{{written}}" }""");
            using var data = new GameData(root);
            if (valid)
            {
                Assert.Equal(new Microsoft.Xna.Framework.Color(255, 128, 0), data.Load<TownWellMist>("Color.json").Shadow);
            }
            else
            {
                InvalidDataException error = Assert.Throws<InvalidDataException>(() => data.Load<TownWellMist>("Color.json"));
                Assert.Contains("Color.json, line 1", error.Message);
                Assert.Contains("#RRGGBB", error.Message);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Writing a file replaces the old one whole, makes its folder if needed and leaves no temporary file behind.</summary>
    [Fact]
    public void WrittenFilesReplaceTheOldOneAndLeaveNothingBehind()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            using var data = new GameData(root);
            data.WriteText("New/Folder/File.json", "first");
            data.WriteText("New/Folder/File.json", "second");

            Assert.Equal("second", File.ReadAllText(Path.Combine(root, "New/Folder/File.json")));
            Assert.Equal(["File.json"], Directory.GetFiles(Path.Combine(root, "New/Folder")).Select(Path.GetFileName));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
