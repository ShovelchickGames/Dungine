// 261207_code
// 261211_documentation

namespace Dungine.Audio;

/// <summary>
/// One short stretch of the announcer's speech, such as a vowel or the closed lips of a "b": where the mouth and voice
/// are heading and how long they take. A pitch or formant of 0 stays where the stretch before left it.
/// </summary>
/// <param name="Milliseconds">How long the stretch lasts.</param>
/// <param name="BlendMilliseconds">How long the mouth takes to move from the stretch before to this one. A long blend makes a gliding vowel.</param>
/// <param name="Pitch">The pitch in hertz reached at the end of the stretch.</param>
/// <param name="F1">The first formant, in hertz.</param>
/// <param name="F2">The second formant, in hertz.</param>
/// <param name="F3">The third formant, in hertz.</param>
/// <param name="Voice">How strongly the vocal folds sound, from 0 to 1.</param>
/// <param name="Friction">How much hiss or burst is made at the teeth and lips, from 0 to 1.</param>
/// <param name="FrictionHertz">Where that hiss sits, in hertz.</param>
/// <param name="NasalHertz">The pitch the nose takes away in an "m" or "n", in hertz; 0 when the nose is closed.</param>
internal sealed record AnnouncerSegment(float Milliseconds, float BlendMilliseconds = 30, float Pitch = 0, float F1 = 0,
    float F2 = 0, float F3 = 0, float Voice = 0, float Friction = 0, float FrictionHertz = 3000, float NasalHertz = 0);

/// <summary>
/// A way the announcer sounds. The words stay as written; the style says how big and rough the throat that says them
/// is, how slowly it goes, and the loudspeaker and hall it is heard through.
/// </summary>
/// <param name="Breath">How much air is heard with the voice, from 0 to 1.</param>
/// <param name="Jitter">How unevenly each cycle of the voice is timed, as a part of the cycle.</param>
/// <param name="Drive">How hard the voice is pushed, as through a loud public address system: 1 is nearly clean.</param>
/// <param name="EchoMix">How loud the hall's echo is against the voice, from 0 to 1.</param>
/// <param name="EchoSeconds">How long the hall's echo takes to die away.</param>
/// <param name="PitchScale">What the written pitches are multiplied by; under 1 is deeper.</param>
/// <param name="FormantScale">What the written formants are multiplied by; under 1 is a bigger throat.</param>
/// <param name="Stretch">What the length of each held sound is multiplied by; over 1 is slower. Bursts keep their length.</param>
/// <param name="WordPauseMilliseconds">Extra silence after each word.</param>
/// <param name="WordFall">How far each word's pitch is punched up at its start and falls by its end, as a part of the pitch.</param>
/// <param name="Rasp">How gravelly the voice is, from 0 to 1: every other cycle is weaker and late, as in a growl.</param>
/// <param name="SpeakerHertz">The highest pitch an arcade loudspeaker lets through, in hertz; 0 for no loudspeaker.</param>
/// <param name="SlapMilliseconds">How long after the voice the far wall of an arena answers.</param>
/// <param name="SlapMix">How loud that answer is against the voice, from 0 to 1; 0 for none.</param>
internal sealed record AnnouncerStyle(float Breath, float Jitter, float Drive, float EchoMix, float EchoSeconds,
    float PitchScale = 1, float FormantScale = 1, float Stretch = 1, float WordPauseMilliseconds = 0, float WordFall = 0,
    float Rasp = 0, float SpeakerHertz = 0, float SlapMilliseconds = 0, float SlapMix = 0);

/// <summary>
/// <c>AppData/Game/Audio/Voice/CheatCode.json</c>: the one announcer voice and everything it can say, written out sound by sound so that
/// each line can be tuned by ear, and the styles it can say them in.
/// </summary>
/// <param name="SampleRate">Samples a second.</param>
/// <param name="Volume">The loudest sample of a line, from 0 to 1.</param>
/// <param name="Style">The name of the style in <paramref name="Styles"/> that is heard.</param>
/// <param name="Styles">The styles by name.</param>
/// <param name="Words">The words by name, each its stretches of sound in order.</param>
/// <param name="Lines">The lines by name, each the names of its words in order.</param>
internal sealed record AnnouncerSettings(int SampleRate, float Volume, string Style, Dictionary<string, AnnouncerStyle> Styles,
    Dictionary<string, AnnouncerSegment[]> Words, Dictionary<string, string[]> Lines)
{
    /// <summary>Checks that every number is in range, the chosen style exists and every line is made of words that exist.</summary>
    /// <param name="file">The file the settings came from, used in the error message.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">Something is out of range or missing.</exception>
    public AnnouncerSettings Validate(string file)
    {
        void Check(bool fine, string problem)
        {
            if (!fine)
                throw new InvalidDataException($"{file}: {problem}.");
        }

        Check(SampleRate is >= 16000 and <= 48000, "sampleRate must be 16000 to 48000");
        Check(Volume is > 0 and <= 1, "volume must be over 0 and at most 1");
        Check(Styles.ContainsKey(Style), $"the style \"{Style}\" is not in styles");
        foreach ((string name, AnnouncerStyle style) in Styles)
        {
            Check(style.Breath is >= 0 and <= 1, $"{name}: breath must be 0 to 1");
            Check(style.Jitter is >= 0 and <= 0.05f, $"{name}: jitter must be 0 to 0.05");
            Check(style.Drive is >= 0.5f and <= 8, $"{name}: drive must be 0.5 to 8");
            Check(style.EchoMix is >= 0 and <= 1, $"{name}: echoMix must be 0 to 1");
            Check(style.EchoSeconds is >= 0 and <= 3, $"{name}: echoSeconds must be 0 to 3");
            Check(style.PitchScale is >= 0.4f and <= 2, $"{name}: pitchScale must be 0.4 to 2");
            Check(style.FormantScale is >= 0.5f and <= 1.5f, $"{name}: formantScale must be 0.5 to 1.5");
            Check(style.Stretch is >= 0.5f and <= 3, $"{name}: stretch must be 0.5 to 3");
            Check(style.WordPauseMilliseconds is >= 0 and <= 1000, $"{name}: wordPauseMilliseconds must be 0 to 1000");
            Check(style.WordFall is >= 0 and <= 0.5f, $"{name}: wordFall must be 0 to 0.5");
            Check(style.Rasp is >= 0 and <= 1, $"{name}: rasp must be 0 to 1");
            Check(style.SpeakerHertz is 0 or >= 1000 and <= 10000, $"{name}: speakerHertz must be 0 or 1000 to 10000");
            Check(style.SlapMilliseconds is >= 0 and <= 500, $"{name}: slapMilliseconds must be 0 to 500");
            Check(style.SlapMix is >= 0 and <= 1, $"{name}: slapMix must be 0 to 1");
        }

        foreach ((string word, AnnouncerSegment[] segments) in Words)
            Check(segments.All(segment => segment.Milliseconds is > 0 and <= 2000), $"the word \"{word}\" has a stretch outside 0 to 2000 milliseconds");
        foreach ((string line, string[] words) in Lines)
            Check(words.Length > 0 && words.All(Words.ContainsKey), $"the line \"{line}\" is empty or names a word that is not in words");
        return this;
    }
}
