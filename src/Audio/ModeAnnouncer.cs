// 261207_code
// 261211_documentation

using System.Runtime.InteropServices;
using Dungine.Data;
using Microsoft.Xna.Framework.Audio;

namespace Dungine.Audio;

/// <summary>
/// Says the announcer's lines from a place that outlives any one screen, so an announcement is not cut off when the
/// screen that made it is left. The speech is made by <see cref="AnnouncerSynthesizer"/>, never played from a recording;
/// each line is made the first time it is said and kept.
/// </summary>
/// <remarks>If the computer has no audio device the announcer stays quiet, as the rest of the game's sounds do.</remarks>
internal sealed class ModeAnnouncer : IDisposable
{
    private const string AnnouncerFile = "Game/Audio/Voice/CheatCode.json";

    private readonly AnnouncerSettings _settings;
    private readonly Dictionary<string, SoundEffect> _lines = [];
    private SoundEffectInstance? _sounding;

    /// <summary>Loads the announcer's voice and words.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    public ModeAnnouncer(GameData data) => _settings = data.Load<AnnouncerSettings>(AnnouncerFile).Validate(AnnouncerFile);

    /// <summary>Says a line, cutting off any line still sounding.</summary>
    /// <param name="line">The name of the line in <c>Game/Audio/Voice/CheatCode.json</c>.</param>
    /// <exception cref="InvalidDataException">There is no line with that name.</exception>
    public void Say(string line)
    {
        try
        {
            if (!_lines.TryGetValue(line, out SoundEffect? effect))
            {
                short[] samples = AnnouncerSynthesizer.Render(_settings, line);
                effect = new SoundEffect(MemoryMarshal.AsBytes(samples.AsSpan()).ToArray(), _settings.SampleRate, AudioChannels.Mono);
                _lines.Add(line, effect);
            }

            _sounding?.Dispose();
            _sounding = effect.CreateInstance();
            _sounding.Play();
        }
        catch (NoAudioHardwareException)
        {
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _sounding?.Dispose();
        foreach (SoundEffect effect in _lines.Values)
            effect.Dispose();
    }
}
