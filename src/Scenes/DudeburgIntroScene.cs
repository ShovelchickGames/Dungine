// 261208_code
// 261208_documentation

using System.Runtime.InteropServices;
using Dungine.Audio;
using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Plays the two parts of the Dudeburg story in separate scrolling columns.</summary>
internal sealed class DudeburgIntroScene : IScene
{
    private const string SettingsFile = "Game/Intro/Intro.json";
    private const string VoicesFile = "Game/Voices.json";
    private const string PronunciationsFile = "Game/Pronunciations.json";
    private static readonly string[] Headings = ["One", "Two"];
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly IntroSettings _settings;
    private readonly SpriteBatch _sprites;
    private readonly UiFont _font;
    private readonly Chapter[] _chapters;
    private readonly int _sampleRate;
    private SoundEffect? _generatedSound;
    private SoundEffectInstance? _voice;
    private int _chapter;
    private double _elapsed;
    private double _duration;

    /// <summary>Loads the story and prepares its narration before the scroll begins.</summary>
    public DudeburgIntroScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<IntroSettings>(SettingsFile);
        string[] story = ReadChapters(data.AssetPath(_settings.Script));
        VoiceSettings voices = data.Load<VoiceSettings>(VoicesFile).Validate(VoicesFile);
        VoiceProfile narrator = voices.Find(_settings.Voice, VoicesFile);
        Lexicon lexicon = data.Load<PronunciationSettings>(PronunciationsFile).Build(PronunciationsFile);
        _sampleRate = voices.SampleRate;
        _font = new UiFont(device, data, _settings.Font);
        _sprites = new SpriteBatch(device);
        _chapters = [.. story.Select(text => new Chapter(text, Task.Run(() => RenderNarration(text, narrator, voices, lexicon))))];
    }

    /// <summary>Reads the two Markdown sections and normalizes whitespace for speech and word wrapping.</summary>
    internal static string[] ReadChapters(string path)
    {
        var sections = new List<string>[Headings.Length];
        int active = -1;
        foreach (string line in File.ReadLines(path))
        {
            string text = line.Trim();
            if (text.StartsWith("## ", StringComparison.Ordinal))
            {
                active = Array.IndexOf(Headings, text[3..].Trim());
                if (active >= 0)
                {
                    if (sections[active] is not null)
                        throw new InvalidDataException($"{path} repeats the {Headings[active]} section.");
                    sections[active] = [];
                }
            }
            else if (active >= 0 && text.Length > 0)
            {
                sections[active].AddRange(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            }
        }

        return [.. sections.Select((words, index) => words is { Count: > 0 }
            ? string.Join(' ', words)
            : throw new InvalidDataException($"{path} needs a nonempty {Headings[index]} section."))];
    }

    /// <summary>Prepares the narrator's mono 16-bit audio off the game thread.</summary>
    internal static byte[] RenderNarration(string text, VoiceProfile narrator, VoiceSettings voices, Lexicon lexicon) =>
        MemoryMarshal.AsBytes(AnnouncerSynthesizer.RenderNarration(text, narrator, voices, lexicon).AsSpan()).ToArray();

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        if (input.SkipPressed || (input.Clicked && SkipArea().Contains(input.Pointer)))
            return _next();

        Chapter chapter = _chapters[_chapter];
        if (_duration == 0)
        {
            if (!chapter.Narration.IsCompleted)
                return this;

            byte[] pcm = chapter.Narration.GetAwaiter().GetResult();
            _duration = pcm.Length / (sizeof(short) * (double)_sampleRate);
            if (_duration == 0)
                throw new InvalidDataException($"{_settings.Script}: section {Headings[_chapter]} has no speech.");

            try
            {
                _generatedSound = new SoundEffect(pcm, _sampleRate, AudioChannels.Mono);
                _voice = _generatedSound.CreateInstance();
                _voice.Play();
            }
            catch (NoAudioHardwareException)
            {
                ReleaseVoice();
            }
            return this;
        }

        if (_voice?.State == SoundState.Paused)
            _voice.Resume();

        _elapsed += elapsed.TotalSeconds;
        if (_elapsed < _duration || _voice?.State == SoundState.Playing)
            return this;

        ReleaseVoice();
        _duration = _elapsed = 0;
        return ++_chapter == _chapters.Length ? _next() : this;
    }

    /// <inheritdoc/>
    public void Pause()
    {
        if (_voice?.State == SoundState.Playing)
            _voice.Pause();
    }

    /// <summary>Locates the visible skip control in the current viewport.</summary>
    private Rectangle SkipArea()
    {
        Viewport view = _device.Viewport;
        float size = view.Height * 0.032f;
        int width = (int)MathF.Ceiling(_font.Width(_settings.SkipText, size) + size);
        int height = (int)MathF.Ceiling(size * 1.6f);
        return new Rectangle((view.Width - width) / 2, (int)(view.Height * 0.96f) - height, width, height);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        if (view.Width <= 0 || view.Height <= 0)
            return;

        float width = view.Width;
        float height = view.Height;
        float size = height * 0.038f;
        float columnWidth = width * 0.39f;
        float scrollTop = height * 0.24f;
        float scrollBottom = height * 0.86f;
        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _font.SetTransform(Matrix.Identity);
        _font.DrawMiddle(_sprites, _settings.Title, new Vector2(width / 2, height * 0.10f),
            height * 0.068f, _settings.HeadingColor, width * 0.9f);

        for (int i = 0; i < Headings.Length; i++)
        {
            float x = width * (i == 0 ? 0.07f : 0.54f);
            _font.DrawLeft(_sprites, Headings[i], new Vector2(x, height * 0.18f), size,
                _settings.HeadingColor * (i == _chapter ? 1f : 0.55f));
            if (i == _chapter && _duration > 0)
                DrawChapter(_chapters[i], x, columnWidth, size, scrollTop, scrollBottom);
        }

        Rectangle skip = SkipArea();
        _font.DrawMiddle(_sprites, _settings.SkipText, skip.Center.ToVector2(),
            height * 0.032f, _settings.HeadingColor, skip.Width);
        _sprites.End();
    }

    /// <summary>Draws the active column, fading each line at the top and bottom of the scroll area.</summary>
    private void DrawChapter(Chapter chapter, float x, float width, float size, float top, float bottom)
    {
        if (chapter.WrappedWidth != width || chapter.WrappedSize != size)
        {
            chapter.Lines = _font.Wrap(chapter.Text, size, width, int.MaxValue);
            chapter.WrappedWidth = width;
            chapter.WrappedSize = size;
        }

        float step = size * 1.4f;
        float start = MathHelper.Lerp(top, bottom, 0.66f);
        float end = top - (chapter.Lines.Count - 1) * step;
        float y = MathHelper.Lerp(start, end, (float)Math.Min(_elapsed / _duration, 1));
        foreach (string line in chapter.Lines)
        {
            float opacity = Math.Clamp(Math.Min(y - top, bottom - size - y) / step, 0f, 1f);
            if (opacity > 0)
                _font.DrawLeft(_sprites, line, new Vector2(x, y), size, _settings.TextColor * opacity, width);
            y += step;
        }
    }

    /// <summary>Disposes the current playback and any audio synthesized for it.</summary>
    private void ReleaseVoice()
    {
        _voice?.Dispose();
        _voice = null;
        _generatedSound?.Dispose();
        _generatedSound = null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        ReleaseVoice();
        _sprites.Dispose();
        _font.Dispose();
    }

    /// <summary>Defines the intro's source, styling and speech settings.</summary>
    private sealed record IntroSettings(string Script, string Font, string Title, string SkipText,
        Color BackgroundColor, Color TextColor, Color HeadingColor, string Voice);

    /// <summary>Holds a chapter's script, prepared speech and wrapped display lines.</summary>
    private sealed class Chapter(string text, Task<byte[]> narration)
    {
        public string Text { get; } = text;
        public Task<byte[]> Narration { get; } = narration;
        public List<string> Lines { get; set; } = [];
        public float WrappedWidth { get; set; }
        public float WrappedSize { get; set; }
    }
}
