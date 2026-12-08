using Dungine.Audio;
using Dungine.Data;
using Xunit;
namespace Dungine.Tests;
public class ZzTempRender
{
    [Fact]
    public void Render()
    {
        string o = Environment.GetEnvironmentVariable("RENDER_OUT") ?? "";
        if (o == "") return;
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        var all = data.Load<AnnouncerSettings>("Game/Announcer.json");
        foreach (var style in all.Styles.Keys)
        foreach (var line in all.Lines.Keys)
        {
            var a = all with { Style = style };
            var s = AnnouncerSynthesizer.Render(a, line);
            using var w = new BinaryWriter(File.Create(Path.Combine(o, style + "-" + line + ".wav")));
            w.Write("RIFF"u8); w.Write(36 + s.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(a.SampleRate); w.Write(a.SampleRate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(s.Length * 2);
            foreach (var x in s) w.Write(x);
        }
    }
}
