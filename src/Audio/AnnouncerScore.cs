// 261207_code
// 261207_documentation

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
/// AppData/Game/Announcer.json: the one announcer voice and everything it can say, written out sound by sound so that
/// each line can be tuned by ear.
/// </summary>
/// <param name="SampleRate">Samples a second.</param>
/// <param name="Volume">The loudest sample of a line, from 0 to 1.</param>
/// <param name="Breath">How much air is heard with the voice, from 0 to 1.</param>
/// <param name="Jitter">How unevenly each cycle of the voice is timed, as a part of the cycle.</param>
/// <param name="Drive">How hard the voice is pushed, as through a loud public address system: 1 is nearly clean.</param>
/// <param name="EchoMix">How loud the hall's echo is against the voice, from 0 to 1.</param>
/// <param name="EchoSeconds">How long the hall's echo takes to die away.</param>
/// <param name="Words">The words by name, each its stretches of sound in order.</param>
/// <param name="Lines">The lines by name, each the names of its words in order.</param>
internal sealed record AnnouncerSettings(int SampleRate, float Volume, float Breath, float Jitter, float Drive,
    float EchoMix, float EchoSeconds, Dictionary<string, AnnouncerSegment[]> Words, Dictionary<string, string[]> Lines)
{
    /// <summary>Checks that every number is in range and every line is made of words that exist.</summary>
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
        Check(Breath is >= 0 and <= 1, "breath must be 0 to 1");
        Check(Jitter is >= 0 and <= 0.05f, "jitter must be 0 to 0.05");
        Check(Drive is >= 0.5f and <= 8, "drive must be 0.5 to 8");
        Check(EchoMix is >= 0 and <= 1, "echoMix must be 0 to 1");
        Check(EchoSeconds is >= 0 and <= 3, "echoSeconds must be 0 to 3");
        foreach ((string word, AnnouncerSegment[] segments) in Words)
            Check(segments.All(segment => segment.Milliseconds is > 0 and <= 2000), $"the word \"{word}\" has a stretch outside 0 to 2000 milliseconds");

        foreach ((string line, string[] words) in Lines)
            Check(words.Length > 0 && words.All(Words.ContainsKey), $"the line \"{line}\" is empty or names a word that is not in words");
        return this;
    }
}
