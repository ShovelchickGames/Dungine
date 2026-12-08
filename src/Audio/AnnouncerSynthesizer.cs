// 261207_code
// 261207_documentation

using static Dungine.Audio.SynthesisMath;

namespace Dungine.Audio;

/// <summary>
/// Makes the announcer's lines from the hand-written sounds of <see cref="AnnouncerSettings"/>. Unlike
/// <see cref="FormantSynthesizer"/>, which has to say any text, it is told exactly how every sound goes, passes the
/// voice through its formant filters one after another (as a throat does), and finishes it with a public address
/// system's push and a hall's echo. It is meant for the few fixed lines, made once and kept.
/// </summary>
internal static class AnnouncerSynthesizer
{
    private const int ControlInterval = 8;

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

    // The delays of the echo's repeating and smearing filters, in seconds, chosen so that they do not line up.
    private static readonly float[] CombSeconds = [0.0297f, 0.0371f, 0.0411f, 0.0437f];
    private static readonly float[] SmearSeconds = [0.005f, 0.0017f];

    /// <summary>Where the mouth and voice are at one moment.</summary>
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

        AnnouncerSegment[] segments = [.. words.SelectMany(word => settings.Words[word])];
        int rate = settings.SampleRate;
        int spoken = segments.Sum(segment => Samples(segment.Milliseconds, rate));
        var sound = new float[spoken + (int)(settings.EchoSeconds * rate)];
        Speak(settings, segments, sound.AsSpan(0, spoken));
        Finish(settings, sound);

        var samples = new short[sound.Length];
        for (int i = 0; i < sound.Length; i++)
            samples[i] = (short)MathF.Round(sound[i] * short.MaxValue);
        return samples;
    }

    private static int Samples(float milliseconds, int rate) => (int)MathF.Round(milliseconds * rate / 1000);

    // The throat and mouth: a glottal pulse through a chain of resonances, with hiss made beside it.
    private static void Speak(AnnouncerSettings settings, AnnouncerSegment[] segments, Span<float> destination)
    {
        int rate = settings.SampleRate;
        Resonator nasal = default, first = default, second = default, third = default, fourth = default, fifth = default, sixth = default, friction = default;
        AntiResonator nose = default;
        nasal.TuneForChain(NasalHertz, NasalBandwidth, rate);
        fourth.TuneForChain(FourthHertz, FourthBandwidth, rate);
        fifth.TuneForChain(FifthHertz, FifthBandwidth, rate);
        sixth.TuneForChain(SixthHertz, SixthBandwidth, rate);
        float tilt = 1 - MathF.Exp(-2 * MathF.PI * TiltHertz / rate);

        var shape = new Shape(100, 500, 1500, 2500, 0, 0, 3000, NasalHertz);
        float phase = 0, flow = 0, soft = 0, speed = 1, gain = 1, lastNoise = 0;
        uint noise = 0x2545F491;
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
                    speed = 1 + settings.Jitter * NoiseFrom(noise);
                    noise = NextNoise(noise);
                    gain = 1 + 3 * settings.Jitter * NoiseFrom(noise);
                }

                float open = GlottalFlow(phase);
                float pulse = (open - flow) / step * gain;
                flow = open;
                noise = NextNoise(noise);
                float air = NoiseFrom(noise);
                soft += (pulse - soft) * tilt;
                float source = (soft + air * settings.Breath * (0.3f + open)) * shape.Voice * VoiceGain;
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

    // The loudspeakers and the hall: rumble out, a firm push, an echo, and the loudest sample set to the volume.
    private static void Finish(AnnouncerSettings settings, float[] sound)
    {
        int rate = settings.SampleRate;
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
            sound[i] = MathF.Tanh(settings.Drive * sound[i]);
        if (settings.EchoMix > 0 && settings.EchoSeconds > 0)
            Echo(settings, sound);

        // The very end fades away.
        int fade = Math.Min(sound.Length, rate / 20);
        for (int i = 0; i < fade; i++)
            sound[sound.Length - fade + i] *= (fade - i - 1f) / fade;
        Normalise(sound, settings.Volume);
    }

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

    // A small Schroeder reverberator: four repeating delays side by side, then two that smear the repeats together.
    private static void Echo(AnnouncerSettings settings, float[] sound)
    {
        int rate = settings.SampleRate;
        var wet = new float[sound.Length];
        foreach (float seconds in CombSeconds)
        {
            var line = new float[(int)(seconds * rate)];
            // Each repeat is quieter, so that the echo is 60 decibels down after the echo time.
            float feedback = MathF.Pow(10, -3 * seconds / settings.EchoSeconds);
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
            sound[i] += wet[i] * settings.EchoMix;
    }
}
