// 261207_code
// 261207_documentation

using Dungine.Data;

namespace Dungine.Audio;

/// <summary>
/// Says a line in one of the voices of <c>Game/Voices.json</c> from a place that outlives any one screen, so an
/// announcement is not cut off when the screen that made it is left. The speech is made by the formant engine, never played from a recording.
/// </summary>
internal sealed class ModeAnnouncer : IDisposable
{
    private const string VoicesFile = "Game/Voices.json";
    private const string PronunciationsFile = "Game/Pronunciations.json";

    private readonly VoiceSettings _voices;
    private readonly BabbleVoicePlayer _player;

    /// <summary>Loads the voices and the pronunciation dictionary and opens the sound.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    public ModeAnnouncer(GameData data)
    {
        _voices = data.Load<VoiceSettings>(VoicesFile).Validate(VoicesFile);
        _player = new BabbleVoicePlayer(_voices, data.Load<PronunciationSettings>(PronunciationsFile).Build(PronunciationsFile));
    }

    /// <summary>Says a line, cutting off any line still sounding.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The name of the voice in <c>Game/Voices.json</c>.</param>
    /// <exception cref="InvalidDataException">There is no voice with that name.</exception>
    public void Say(string text, string voice) => _player.Speak(text, _voices.Find(voice, VoicesFile));

    /// <inheritdoc/>
    public void Dispose() => _player.Dispose();
}
