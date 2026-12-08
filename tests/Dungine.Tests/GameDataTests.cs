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

    /// <summary>Every settings file loads, and the images and sounds they name are there.</summary>
    [Fact]
    public void ShippedFilesLoadAndTheirAssetsExist()
    {
        using var data = new GameData(Root);

        data.Load<GameSettings>("Game/Game.json");
        data.Load<InputSettings>("Game/Input.json");
        data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        StudioIntroSettings intro = data.Load<StudioIntroSettings>("Game/SGIntro/SGIntro.json");
        FontFile introFont = data.Load<FontFile>(intro.Ident.WordmarkFont);
        DungineSettings dungine = data.Load<DungineSettings>("Dungine/Dungine.json");
        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        FontFile font = data.Load<FontFile>(board.Font);
        FontFile cardFont = data.Load<FontFile>(board.CardFont);
        FontFile shardFont = data.Load<FontFile>(board.ShardFont);
        MatchSettings match = data.Load<MatchSettings>("Match.json");

        string[] assets =
        [
            introFont.File,
            Assert.IsType<string>(intro.Music),
            dungine.Frames,
            dungine.Sound,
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

        using ZipArchive frames = ZipFile.OpenRead(Path.Combine(Root, dungine.Frames));
        Assert.Equal(8.5, frames.Entries.Count / dungine.FramesPerSecond);
        Assert.Equal(Enumerable.Range(0, frames.Entries.Count).Select(i => $"frame-{i:D4}.png"),
            frames.Entries.Select(frame => frame.Name).Order(StringComparer.Ordinal));
    }
}
