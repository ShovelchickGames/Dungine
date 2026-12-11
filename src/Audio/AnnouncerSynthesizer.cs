// 261211_code
// 261211_documentation

using static Dungine.Audio.SynthesisMath;

namespace Dungine.Audio;

/// <summary>
/// Makes the announcer's lines from the hand-written sounds of <see cref="AnnouncerSettings"/>. Unlike
/// <see cref="FormantSynthesizer"/>, which has to say any text, it is told exactly how every sound goes, passes the
/// voice through its formant filters one after another (as a throat does), and finishes it with a public address
/// system's push and a hall's echo, all as its chosen <see cref="AnnouncerStyle"/> says. It is meant for the few fixed
/// lines, made once and kept, and for the Dudeburg intro's narration (see <see cref="RenderNarration"/>).
/// </summary>
internal static class AnnouncerSynthesizer
{
    // Every this many samples, the filters are tuned to where the glide has reached. Tuning is the costly part of a sample.
    private const int ControlInterval = 8;

    // How long the second half of a two-part vowel is in narration, as a part of a vowel of its own.
    private const float OffglideLength = 0.5f;

    // The widths of the resonances, in hertz, and the fixed higher formants of a large throat.
    private const float FirstBandwidth = 80;
    private const float SecondBandwidth = 100;
    private const float ThirdBandwidth = 140;
    private const float NasalHertz = 270;
    private const float NasalBandwidth = 100;
    private const float FourthHertz = 3100;
    private const float FourthBandwidth = 220;
    private const float FifthHertz = 3700;
    private const float FifthBandwidth = 280;
    private const float SixthHertz = 4900;
    private const float SixthBandwidth = 700;

    // How loud the voiced sound and the hiss are made against each other.
    private const float VoiceGain = 0.12f;
    private const float FrictionGain = 0.35f;

    // The glottal pulse's edge is softened above this pitch, in hertz.
    private const float TiltHertz = 2800;

    // Pitches below this are taken out of the finished line, in hertz.
    private const float RumbleHertz = 45;

    // The slow unsteadiness of a held note, as a part of the pitch.
    private const float Wobble = 0.008f;

    // Stretches at least this long are held sounds, which a style may slow down; shorter ones are bursts and closures.
    private const float HeldMilliseconds = 80;

    // At full rasp, how much weaker and how much later every other cycle of the voice is, as parts of it.
    private const float RaspWeakening = 0.7f;
    private const float RaspLateness = 0.12f;

    // How much of each answer from the far wall comes back again.
    private const float SlapReturn = 0.35f;

    // The delays of the echo's repeating and smearing filters, in seconds, chosen so that they do not line up.
    private static readonly float[] CombSeconds = [0.0297f, 0.0371f, 0.0411f, 0.0437f];
    private static readonly float[] SmearSeconds = [0.005f, 0.0017f];

    /// <summary>Where the mouth and voice are at one moment.</summary>
    /// <param name="Pitch">The pitch, in hertz.</param>
    /// <param name="F1">The first formant, in hertz.</param>
    /// <param name="F2">The second formant, in hertz.</param>
    /// <param name="F3">The third formant, in hertz.</param>
    /// <param name="Voice">How strongly the vocal folds sound, from 0 to 1.</param>
    /// <param name="Friction">How much hiss is made, from 0 to 1.</param>
    /// <param name="FrictionHertz">Where that hiss sits, in hertz.</param>
    /// <param name="NasalHertz">The pitch the nose takes away, in hertz.</param>
    private record struct Shape(float Pitch, float F1, float F2, float F3, float Voice, float Friction, float FrictionHertz, float NasalHertz);

    /// <summary>Makes a line.</summary>
    /// <param name="settings">The voice and its words.</param>
    /// <param name="line">The name of the line in <see cref="AnnouncerSettings.Lines"/>.</param>
    /// <returns>The line as 16-bit samples of one channel, including the echo's tail.</returns>
    /// <exception cref="InvalidDataException">There is no line with that name.</exception>
    public static short[] Render(AnnouncerSettings settings, string line)
    {
        if (!settings.Lines.TryGetValue(line, out string[]? words))
            throw new InvalidDataException($"The announcer has no line named \"{line}\". It has {string.Join(", ", settings.Lines.Keys)}.");

        AnnouncerStyle style = settings.Styles[settings.Style];
        AnnouncerSegment[] segments = [.. words.SelectMany(word => Styled(settings.Words[word], style))];
        return Render(segments, style, settings.SampleRate, settings.Volume);
    }

    /// <summary>Renders story text through the same vocal tract as the mode announcements.</summary>
    /// <param name="text">The story, one paragraph per line.</param>
    /// <param name="voice">The narrator.</param>
    /// <param name="settings">The sample rate and overall volume.</param>
    /// <param name="lexicon">The pronunciation dictionary.</param>
    /// <param name="paragraphPauseSeconds">Silence between paragraphs, added to the pause that ends a sentence.</param>
    /// <returns>The speech as 16-bit samples of one channel.</returns>
    internal static short[] RenderNarration(string text, VoiceProfile voice, VoiceSettings settings, Lexicon lexicon,
        float paragraphPauseSeconds)
    {
        // A gentle low-pass softens the close-miked voice. The arena echo and rasp stay off.
        var style = new AnnouncerStyle(Breath: voice.NoiseFraction, Jitter: voice.Jitter,
            Drive: 0.65f, EchoMix: 0, EchoSeconds: 0, FormantScale: voice.FormantScale, SpeakerHertz: 3600);
        var segments = new List<AnnouncerSegment>();
        foreach (string paragraph in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segments.Count > 0 && paragraphPauseSeconds > 0)
                segments.Add(new AnnouncerSegment(paragraphPauseSeconds * 1000, BlendMilliseconds: 16));
            AddSpeech(paragraph, voice, lexicon, segments);
        }

        return Render([.. segments], style, settings.SampleRate, settings.Volume * voice.Volume);
    }

    /// <summary>Adds the score of one paragraph, whose phrases and pitch are shaped on their own.</summary>
    /// <param name="text">The paragraph.</param>
    /// <param name="voice">The narrator.</param>
    /// <param name="lexicon">The pronunciation dictionary.</param>
    /// <param name="segments">The score so far, which the paragraph's stretches of sound are added to.</param>
    private static void AddSpeech(string text, VoiceProfile voice, Lexicon lexicon, List<AnnouncerSegment> segments)
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        int count = LetterToSound.Translate(text, units, lexicon);
        ReadOnlySpan<SpeechUnit> speech = units.AsSpan(0, count);
        float lastPitch = 0, lastLevel = 0;
        for (int i = 0; i < count; i++)
        {
            SpeechUnit unit = speech[i];
            if (unit.Kind != UnitKind.Sound)
            {
                if (unit.Kind == UnitKind.WordGap && i > 0 && speech[i - 1].Kind == UnitKind.SentenceGap)
                    continue;
                bool clause = i > 0 && speech[i - 1].Ending == PhraseEnding.Continue;
                float gap = unit.Kind == UnitKind.WordGap ? voice.WordGapSeconds
                    : voice.SentenceGapSeconds * (clause ? 0.45f : 1f);
                // Join voiced sounds across ordinary word boundaries.
                if (unit.Kind == UnitKind.WordGap && i > 0 && i + 1 < count
                    && IsVoiced(speech[i - 1]) && IsVoiced(speech[i + 1]))
                    continue;
                if (gap > 0)
                    segments.Add(new AnnouncerSegment(gap * 1000, BlendMilliseconds: 16));
                continue;
            }

            FormantSynthesizer.Phone phone = FormantSynthesizer.PhoneOf(unit.Phoneme);
            float duration = 1000 * voice.SyllableSeconds * FormantSynthesizer.Lengthening(speech, i);
            float pitch = FormantSynthesizer.PitchFor(unit, voice);
            float level = phone.Voicing * phone.Loudness;
            if (LetterToSound.IsVowel(unit.Phoneme))
            {
                // Reduced syllables sit closer to a quiet schwa. Stress comes from both level and pitch.
                if (unit.Stress == SpeechStress.Reduced)
                {
                    phone = phone with
                    {
                        First = float.Lerp(phone.First, 500, 0.35f),
                        Second = float.Lerp(phone.Second, 1500, 0.35f),
                    };
                    level *= 0.72f;
                }
                else if (unit.Stress == SpeechStress.Normal)
                {
                    level *= 0.90f;
                }
            }

            // One broad rise and fall per phrase keeps the contour from stepping up on every stressed word.
            pitch *= 1 + 0.09f * MathF.Sin(MathF.PI * unit.PhraseProgress);
            level *= 1 - 0.12f * unit.PhraseProgress;

            // The second half of a two-part vowel ("day", "night", "now") is a short slide from the first, on the same
            // breath: said as a full vowel of its own, it splits one syllable into two.
            bool offglide = unit.Phoneme is Phoneme.IY or Phoneme.UW or Phoneme.UH && i > 0
                && speech[i - 1] is { Kind: UnitKind.Sound } before && before.Word == unit.Word && LetterToSound.IsVowel(before.Phoneme);
            if (offglide)
                (duration, pitch, level) = (duration * OffglideLength, lastPitch, lastLevel);
            (lastPitch, lastLevel) = (pitch, level);
            float closure = duration * phone.Closed;
            float nasal = unit.Phoneme is Phoneme.M or Phoneme.N or Phoneme.NG ? 450 : 0;
            if (closure > 0)
                segments.Add(new AnnouncerSegment(closure, BlendMilliseconds: 12, Pitch: pitch, Voice: 0.10f * level));

            segments.Add(new AnnouncerSegment(duration - closure, offglide ? duration : phone.Glide * 1000, pitch,
                phone.First * voice.FormantScale, phone.Second * voice.FormantScale, phone.Third * voice.FormantScale,
                level, phone.Hiss * voice.ConsonantNoiseScale, phone.HissHertz, nasal));
        }
    }

    /// <summary>Checks whether a speech unit can carry voicing across a word boundary.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>Whether it is a voiced sound with the mouth open.</returns>
    private static bool IsVoiced(SpeechUnit unit) =>
        unit.Kind == UnitKind.Sound && FormantSynthesizer.PhoneOf(unit.Phoneme) is { Voicing: > 0, Closed: 0 };

    /// <summary>Runs a prepared score through the vocal tract and applies its playback style.</summary>
    /// <param name="segments">The stretches of sound in order.</param>
    /// <param name="style">How the voice and the room sound.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="volume">The loudest sample of the result, from 0 to 1.</param>
    /// <returns>The sound as 16-bit samples of one channel, including the echo's tail.</returns>
    private static short[] Render(AnnouncerSegment[] segments, AnnouncerStyle style, int rate, float volume)
    {
        int spoken = segments.Sum(segment => Samples(segment.Milliseconds, rate));
        float tail = style.EchoSeconds + (style.SlapMix > 0 ? 3 * style.SlapMilliseconds / 1000 : 0);
        var sound = new float[spoken + (int)(tail * rate)];
        Speak(style, rate, segments, sound.AsSpan(0, spoken));
        Finish(style, rate, volume, sound);

        var samples = new short[sound.Length];
        for (int i = 0; i < sound.Length; i++)
            samples[i] = (short)MathF.Round(sound[i] * short.MaxValue);
        return samples;
    }

    /// <summary>How many samples a stretch of time takes.</summary>
    /// <param name="milliseconds">The time.</param>
    /// <param name="rate">Samples a second.</param>
    /// <returns>The number of samples, rounded.</returns>
    private static int Samples(float milliseconds, int rate) => (int)MathF.Round(milliseconds * rate / 1000);

    /// <summary>A word as the style says it: its throat's size, its pace, its punch and the pause after it.</summary>
    /// <param name="word">The word's stretches of sound as written.</param>
    /// <param name="style">The style.</param>
    /// <returns>The styled stretches, then the style's pause after a word, if it has one.</returns>
    private static IEnumerable<AnnouncerSegment> Styled(AnnouncerSegment[] word, AnnouncerStyle style)
    {
        float total = word.Sum(segment => segment.Milliseconds), done = 0;
        foreach (AnnouncerSegment segment in word)
        {
            done += segment.Milliseconds;
            float stretch = segment.Milliseconds >= HeldMilliseconds ? style.Stretch : 1;
            yield return segment with
            {
                Milliseconds = segment.Milliseconds * stretch,
                BlendMilliseconds = segment.BlendMilliseconds * stretch,
                Pitch = segment.Pitch * style.PitchScale * (1 + style.WordFall * (1 - 2 * done / total)),
                F1 = segment.F1 * style.FormantScale,
                F2 = segment.F2 * style.FormantScale,
                F3 = segment.F3 * style.FormantScale,
            };
        }

        if (style.WordPauseMilliseconds > 0)
            yield return new AnnouncerSegment(style.WordPauseMilliseconds);
    }

    /// <summary>The throat and mouth: a glottal pulse through a chain of resonances, with hiss made beside it.</summary>
    /// <param name="style">The style, for its breath, jitter, rasp and throat size.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="segments">The stretches of sound in order.</param>
    /// <param name="destination">Where the sound goes; its length is the length of all the stretches.</param>
    private static void Speak(AnnouncerStyle style, int rate, AnnouncerSegment[] segments, Span<float> destination)
    {
        float scale = style.FormantScale;
        Resonator nasal = default, first = default, second = default, third = default, fourth = default, fifth = default, sixth = default, friction = default;
        AntiResonator nose = default;
        nasal.TuneForChain(NasalHertz, NasalBandwidth, rate);
        fourth.TuneForChain(FourthHertz * scale, FourthBandwidth, rate);
        fifth.TuneForChain(FifthHertz * scale, FifthBandwidth, rate);
        sixth.TuneForChain(SixthHertz * scale, SixthBandwidth, rate);
        float tilt = 1 - MathF.Exp(-2 * MathF.PI * TiltHertz / rate);

        var shape = new Shape(100, 500, 1500, 2500, 0, 0, 3000, NasalHertz);
        float phase = 0, flow = 0, soft = 0, speed = 1, gain = 1, lastNoise = 0;
        uint noise = 0x2545F491;
        bool weak = false;
        int position = 0;
        foreach (AnnouncerSegment segment in segments)
        {
            var target = new Shape(
                segment.Pitch > 0 ? segment.Pitch : shape.Pitch,
                segment.F1 > 0 ? segment.F1 : shape.F1,
                segment.F2 > 0 ? segment.F2 : shape.F2,
                segment.F3 > 0 ? segment.F3 : shape.F3,
                segment.Voice,
                segment.Friction,
                segment.FrictionHertz,
                segment.NasalHertz > 0 ? segment.NasalHertz : NasalHertz);
            Shape from = shape;
            int length = Samples(segment.Milliseconds, rate);
            float blend = MathF.Max(1, Samples(segment.BlendMilliseconds, rate));
            for (int i = 0; i < length; i++, position++)
            {
                float moved = Math.Min(1, i / blend);
                moved = moved * moved * (3 - 2 * moved);
                shape = new Shape(
                    float.Lerp(from.Pitch, target.Pitch, (i + 1f) / length),
                    float.Lerp(from.F1, target.F1, moved),
                    float.Lerp(from.F2, target.F2, moved),
                    float.Lerp(from.F3, target.F3, moved),
                    float.Lerp(from.Voice, target.Voice, moved),
                    // A burst is sudden, so the hiss does not wait for the mouth.
                    float.Lerp(from.Friction, target.Friction, Math.Min(1, i / (rate * 0.004f))),
                    target.FrictionHertz,
                    float.Lerp(from.NasalHertz, target.NasalHertz, moved));
                if (position % ControlInterval == 0)
                {
                    first.TuneForChain(shape.F1, FirstBandwidth, rate);
                    second.TuneForChain(shape.F2, SecondBandwidth, rate);
                    third.TuneForChain(shape.F3, ThirdBandwidth, rate);
                    nose.Tune(shape.NasalHertz, NasalBandwidth, rate);
                    friction.Tune(shape.FrictionHertz, shape.FrictionHertz * 0.3f, rate);
                }

                float seconds = (float)position / rate;
                float pitch = shape.Pitch * (1 + Wobble * 0.5f * (MathF.Sin(2 * MathF.PI * 4.7f * seconds) + MathF.Sin(2 * MathF.PI * 2.3f * seconds)));
                float step = pitch * speed / rate;
                phase += step;
                if (phase >= 1)
                {
                    phase -= 1;
                    noise = NextNoise(noise);
                    speed = 1 + style.Jitter * NoiseFrom(noise);
                    noise = NextNoise(noise);
                    gain = 1 + 3 * style.Jitter * NoiseFrom(noise);
                    weak = !weak;
                    if (weak)
                    {
                        speed *= 1 - style.Rasp * RaspLateness;
                        gain *= 1 - style.Rasp * RaspWeakening;
                    }
                }

                float open = GlottalFlow(phase);
                float pulse = (open - flow) / step * gain;
                flow = open;
                noise = NextNoise(noise);
                float air = NoiseFrom(noise);
                soft += (pulse - soft) * tilt;
                float source = (soft + air * style.Breath * (0.3f + open)) * shape.Voice * VoiceGain;
                float voiced = sixth.Next(fifth.Next(fourth.Next(third.Next(second.Next(first.Next(nose.Next(nasal.Next(source))))))));

                noise = NextNoise(noise);
                float white = NoiseFrom(noise);
                float hiss = friction.Next(white - lastNoise) * shape.Friction * FrictionGain;
                lastNoise = white;
                destination[position] = voiced + hiss;
            }

            shape = shape with { Pitch = target.Pitch };
        }
    }

    /// <summary>The loudspeakers and the hall: rumble out, a firm push, an echo, and the loudest sample set to the volume.</summary>
    /// <param name="style">The style, for its push, loudspeaker, far wall and echo.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="volume">The loudest sample of the result, from 0 to 1.</param>
    /// <param name="sound">The sound, changed in place.</param>
    private static void Finish(AnnouncerStyle style, int rate, float volume, float[] sound)
    {
        float keep = MathF.Exp(-2 * MathF.PI * RumbleHertz / rate);
        float before = 0, level = 0;
        for (int i = 0; i < sound.Length; i++)
        {
            level = keep * (level + sound[i] - before);
            before = sound[i];
            sound[i] = level;
        }

        Normalise(sound, 1);
        for (int i = 0; i < sound.Length; i++)
            sound[i] = MathF.Tanh(style.Drive * sound[i]);
        if (style.SpeakerHertz > 0)
            Muffle(style.SpeakerHertz, rate, sound);
        if (style.SlapMix > 0 && style.SlapMilliseconds > 0)
            Slap(style, rate, sound);
        if (style.EchoMix > 0 && style.EchoSeconds > 0)
            Echo(style, rate, sound);

        // The very end fades away.
        int fade = Math.Min(sound.Length, rate / 20);
        for (int i = 0; i < fade; i++)
            sound[sound.Length - fade + i] *= (fade - i - 1f) / fade;
        Normalise(sound, volume);
    }

    /// <summary>Scales a sound so that its loudest sample is a given level; a silent sound is left as it is.</summary>
    /// <param name="sound">The sound, changed in place.</param>
    /// <param name="peak">The level of the loudest sample.</param>
    private static void Normalise(float[] sound, float peak)
    {
        float loudest = 0;
        foreach (float sample in sound)
            loudest = Math.Max(loudest, Math.Abs(sample));
        if (loudest <= 0)
            return;

        for (int i = 0; i < sound.Length; i++)
            sound[i] *= peak / loudest;
    }

    /// <summary>An arcade cabinet's loudspeaker: two gentle low-pass filters in a row.</summary>
    /// <param name="hertz">The highest pitch the loudspeaker lets through.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="sound">The sound, changed in place.</param>
    private static void Muffle(float hertz, int rate, float[] sound)
    {
        float share = 1 - MathF.Exp(-2 * MathF.PI * hertz / rate);
        float once = 0, twice = 0;
        for (int i = 0; i < sound.Length; i++)
        {
            once += (sound[i] - once) * share;
            twice += (once - twice) * share;
            sound[i] = twice;
        }
    }

    /// <summary>The far wall of an arena: the voice comes back once, then again more faintly.</summary>
    /// <param name="style">The style, for the wall's delay and loudness.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="sound">The sound, changed in place.</param>
    private static void Slap(AnnouncerStyle style, int rate, float[] sound)
    {
        var line = new float[(int)(style.SlapMilliseconds * rate / 1000)];
        for (int i = 0; i < sound.Length; i++)
        {
            float answer = line[i % line.Length];
            line[i % line.Length] = sound[i] + answer * SlapReturn;
            sound[i] += answer * style.SlapMix;
        }
    }

    /// <summary>A small Schroeder reverberator: four repeating delays side by side, then two that smear the repeats together.</summary>
    /// <param name="style">The style, for the echo's length and loudness.</param>
    /// <param name="rate">Samples a second.</param>
    /// <param name="sound">The sound, changed in place.</param>
    private static void Echo(AnnouncerStyle style, int rate, float[] sound)
    {
        var wet = new float[sound.Length];
        foreach (float seconds in CombSeconds)
        {
            var line = new float[(int)(seconds * rate)];
            // Each repeat is quieter, so that the echo is 60 decibels down after the echo time.
            float feedback = MathF.Pow(10, -3 * seconds / style.EchoSeconds);
            float damped = 0;
            for (int i = 0; i < sound.Length; i++)
            {
                float repeated = line[i % line.Length];
                damped += (repeated - damped) * 0.5f;
                line[i % line.Length] = sound[i] + damped * feedback;
                wet[i] += repeated / CombSeconds.Length;
            }
        }

        foreach (float seconds in SmearSeconds)
        {
            var line = new float[(int)(seconds * rate)];
            for (int i = 0; i < wet.Length; i++)
            {
                float repeated = line[i % line.Length];
                float input = wet[i] + repeated * 0.7f;
                line[i % line.Length] = input;
                wet[i] = repeated - input * 0.7f;
            }
        }

        for (int i = 0; i < sound.Length; i++)
            sound[i] += wet[i] * style.EchoMix;
    }
}
