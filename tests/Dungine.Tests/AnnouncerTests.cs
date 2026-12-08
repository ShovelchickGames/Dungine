// 261207_code
// 261207_documentation

using Dungine.Audio;
using Dungine.Data;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests of the mode announcer: its data and the sound it makes.</summary>
public class AnnouncerTests
{
    private const string File = "Game/Announcer.json";

    private static AnnouncerSettings Load(GameData data) => data.Load<AnnouncerSettings>(File).Validate(File);

    private static GameData ShippedData() => new(Path.Combine(AppContext.BaseDirectory, "AppData"));

    /// <summary>The lines the studio screens name are made, are loud enough to hear and never louder than the volume.</summary>
    [Fact]
    public void StudioScreenLinesSoundAtTheSetVolume()
    {
        using GameData data = ShippedData();
        AnnouncerSettings announcer = Load(data);
        StudioLogoAnnouncements lines = data.Load<StudioLogoSettings>("Game/StudioLogo/StudioLogo.json").Announcements;

        foreach (string line in new[] { lines.Debug, lines.Design })
        {
            short[] samples = AnnouncerSynthesizer.Render(announcer, line);
            int peak = samples.Max(sample => Math.Abs((int)sample));
            Assert.InRange(peak, (announcer.Volume * short.MaxValue) - 2, (announcer.Volume * short.MaxValue) + 2);
            Assert.InRange(samples.Length / (float)announcer.SampleRate, 1.5f, 6);
            Assert.Equal(0, samples[^1]);
        }
    }

    /// <summary>A line sounds the same every time.</summary>
    [Fact]
    public void LinesRepeatExactly()
    {
        using GameData data = ShippedData();
        AnnouncerSettings announcer = Load(data);

        Assert.Equal(AnnouncerSynthesizer.Render(announcer, "DebugModeEnabled"), AnnouncerSynthesizer.Render(announcer, "DebugModeEnabled"));
    }

    /// <summary>A line that does not exist, a word that does not exist and an out-of-range number are refused.</summary>
    [Fact]
    public void BadDataIsRefused()
    {
        using GameData data = ShippedData();
        AnnouncerSettings announcer = Load(data);

        Assert.Throws<InvalidDataException>(() => AnnouncerSynthesizer.Render(announcer, "Nothing"));
        Assert.Throws<InvalidDataException>(() => (announcer with { Lines = new() { ["Bad"] = ["missing"] } }).Validate(File));
        Assert.Throws<InvalidDataException>(() => (announcer with { Volume = 2 }).Validate(File));
    }
}
