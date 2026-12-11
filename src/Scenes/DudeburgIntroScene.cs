// 261211_code
// 261211_documentation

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
    private const string SettingsFile = "World/Dudeburg/Intro/Intro.json";
    private static readonly string[] Headings = ["One", "Two"];
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly IntroSettings _settings;
    private readonly SpriteBatch _sprites;
    private readonly UiFont _font;
    private readonly Texture2D _eastWatercolor;
    private readonly Texture2D _wellWatercolor;
    private readonly Texture2D _watercolorVignette;
    private readonly Chapter[] _chapters;
    private readonly int _sampleRate;
    private SoundEffect? _generatedSound;
    private SoundEffectInstance? _voice;
    private int _chapter;
    private double _elapsed;
    private double _duration;

    /// <summary>Loads the story and prepares its narration before the scroll begins.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The loader for AppData files.</param>
    /// <param name="next">Makes the screen that follows the intro.</param>
    /// <exception cref="InvalidDataException">A setting is out of its range.</exception>
    public DudeburgIntroScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<IntroSettings>(SettingsFile);
        if (_settings.ParagraphPauseSeconds is < 0 or > 5)
            throw new InvalidDataException($"{SettingsFile}: paragraphPauseSeconds must be 0 to 5.");
        if (!float.IsFinite(_settings.WatercolorFadeSeconds) || _settings.WatercolorFadeSeconds <= 0)
            throw new InvalidDataException($"{SettingsFile}: watercolorFadeSeconds must be positive.");
        if (!float.IsFinite(_settings.WatercolorVignetteOpacity) || _settings.WatercolorVignetteOpacity is < 0 or > 1)
            throw new InvalidDataException($"{SettingsFile}: watercolorVignetteOpacity must be 0 to 1.");
        string[] story = ReadChapters(data.AssetPath(_settings.Script));
        VoiceSettings voices = VoiceSettings.Load(data);
        VoiceProfile narrator = voices.Find(_settings.Voice, "the voice files");
        Lexicon lexicon = LoadLexicon(data, _settings.Pronunciations);
        _sampleRate = voices.SampleRate;
        _eastWatercolor = data.LoadTexture(device, _settings.EastWatercolor);
        _wellWatercolor = data.LoadTexture(device, _settings.WellWatercolor);
        _font = new UiFont(device, data, _settings.Font);
        _sprites = new SpriteBatch(device);
        _watercolorVignette = CreateVignette(device);
        _chapters = [.. story.Select(text => new Chapter(text, Task.Run(() => RenderNarration(text, narrator, voices, lexicon, _settings.ParagraphPauseSeconds))))];
    }

    /// <summary>Builds the game's dictionary with the narrator's own words laid over it, so other voices keep theirs.</summary>
    /// <param name="data">The loader for AppData files.</param>
    /// <param name="narratorFile">The narrator's pronunciations file.</param>
    /// <returns>The dictionary.</returns>
    internal static Lexicon LoadLexicon(GameData data, string narratorFile) => PronunciationSettings.Load(data, narratorFile);

    /// <summary>
    /// Reads the body text of the two Markdown sections. No heading is ever part of the story: <c>## One</c> and
    /// <c>## Two</c> only say where each section starts, and every other heading is passed over. A blank line or a heading
    /// ends a paragraph; each section comes back with one paragraph per line and its whitespace normalized, for speech and
    /// word wrapping.
    /// </summary>
    /// <param name="path">The script's full path.</param>
    /// <returns>The two sections' text.</returns>
    /// <exception cref="InvalidDataException">A section is repeated, missing or empty.</exception>
    internal static string[] ReadChapters(string path)
    {
        var sections = new List<List<string>>?[Headings.Length];
        var words = new List<string>();
        int active = -1;

        void EndParagraph()
        {
            if (active >= 0 && words.Count > 0)
                sections[active]!.Add([.. words]);
            words.Clear();
        }

        foreach (string line in File.ReadLines(path))
        {
            string text = line.Trim();
            if (text.StartsWith('#'))
            {
                EndParagraph();
                int section = text.StartsWith("## ", StringComparison.Ordinal) ? Array.IndexOf(Headings, text[3..].Trim()) : -1;
                if (section >= 0)
                {
                    if (sections[section] is not null)
                        throw new InvalidDataException($"{path} repeats the {Headings[section]} section.");
                    sections[section] = [];
                    active = section;
                }
            }
            else if (text.Length == 0)
            {
                EndParagraph();
            }
            else if (active >= 0)
            {
                words.AddRange(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            }
        }

        EndParagraph();
        return [.. sections.Select((paragraphs, index) => paragraphs is { Count: > 0 }
            ? string.Join('\n', paragraphs.Select(paragraph => string.Join(' ', paragraph)))
            : throw new InvalidDataException($"{path} needs a nonempty {Headings[index]} section."))];
    }

    /// <summary>Prepares the narrator's mono 16-bit audio off the game thread.</summary>
    /// <param name="text">The words to read.</param>
    /// <param name="narrator">The narrator's voice.</param>
    /// <param name="voices">The voice settings, with the sample rate.</param>
    /// <param name="lexicon">The pronunciations.</param>
    /// <param name="paragraphPauseSeconds">The pause between paragraphs, in seconds.</param>
    /// <returns>The samples, as bytes.</returns>
    internal static byte[] RenderNarration(string text, VoiceProfile narrator, VoiceSettings voices, Lexicon lexicon,
        float paragraphPauseSeconds) =>
        MemoryMarshal.AsBytes(AnnouncerSynthesizer.RenderNarration(text, narrator, voices, lexicon, paragraphPauseSeconds).AsSpan()).ToArray();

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
    /// <returns>The control's area, in window pixels.</returns>
    private Rectangle SkipArea()
    {
        Viewport view = _device.Viewport;
        float size = view.Height * 0.032f;
        int width = (int)MathF.Ceiling(_font.Width(_settings.SkipText, size) + size);
        int height = (int)MathF.Ceiling(size * 1.6f);
        int center = (int)(view.Width * (_chapter == 0 ? 0.265f : 0.735f));
        return new Rectangle(center - width / 2, (int)(view.Height * 0.96f) - height, width, height);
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
        float scrollTop = height * 0.08f;
        float scrollBottom = height * 0.86f;
        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp);
        _font.SetTransform(Matrix.Identity);

        for (int i = 0; i < Headings.Length; i++)
        {
            float x = width * (i == 0 ? 0.07f : 0.54f);
            if (i != _chapter)
            {
                int split = view.Width / 2;
                var column = new Rectangle(i == 0 ? 0 : split, 0,
                    i == 0 ? split : view.Width - split, view.Height);
                DrawWatercolor(_chapter == 0 ? _eastWatercolor : _wellWatercolor, column);
                continue;
            }

            if (_duration > 0)
                DrawChapter(_chapters[i], x, columnWidth, size, scrollTop, scrollBottom);
        }

        Rectangle skip = SkipArea();
        _font.DrawMiddle(_sprites, _settings.SkipText, skip.Center.ToVector2(),
            height * 0.032f, _settings.HeadingColor, skip.Width);
        _sprites.End();
    }

    /// <summary>Draws an illustration filling the window height, cropped at the sides of a narrow column.</summary>
    /// <param name="watercolor">The illustration.</param>
    /// <param name="column">The column it fills.</param>
    private void DrawWatercolor(Texture2D watercolor, Rectangle column)
    {
        if (_duration <= 0 || column.Width <= 0)
            return;

        float fade = (float)Math.Min(_settings.WatercolorFadeSeconds, _duration / 2);
        float opacity = MathHelper.SmoothStep(0, 1,
            Math.Clamp((float)Math.Min(_elapsed, _duration - _elapsed) / fade, 0, 1));
        float scale = (float)column.Height / watercolor.Height;
        int sourceWidth = Math.Clamp((int)MathF.Round(column.Width / scale), 1, watercolor.Width);
        var source = new Rectangle((watercolor.Width - sourceWidth) / 2, 0, sourceWidth, watercolor.Height);
        int width = Math.Clamp((int)MathF.Round(sourceWidth * scale), 1, column.Width);
        var bounds = new Rectangle(column.X + (column.Width - width) / 2, 0, width, column.Height);
        _sprites.Draw(watercolor, bounds, source, Color.White * opacity);
        _sprites.Draw(_watercolorVignette, bounds, Color.White * (opacity * _settings.WatercolorVignetteOpacity));
    }

    /// <summary>Creates a soft black mask with a clear center and a gradual falloff toward all four edges.</summary>
    /// <param name="device">The graphics device.</param>
    /// <returns>The mask.</returns>
    private static Texture2D CreateVignette(GraphicsDevice device)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float across = 2f * x / (size - 1) - 1f;
                float down = 2f * y / (size - 1) - 1f;
                float side = MathF.Max(MathF.Abs(across), MathF.Abs(down));
                float corner = MathF.Min(MathF.Abs(across), MathF.Abs(down));
                float radius = side + 0.18f * corner * corner;
                float alpha = MathHelper.SmoothStep(0, 1, Math.Clamp((radius - 0.40f) / 0.60f, 0, 1));
                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Draws the active column, fading each line at the top and bottom of the scroll area.</summary>
    /// <param name="chapter">The chapter.</param>
    /// <param name="x">The column's left edge, in window pixels.</param>
    /// <param name="width">The column's width.</param>
    /// <param name="size">The text size.</param>
    /// <param name="top">The top of the scroll area.</param>
    /// <param name="bottom">The bottom of the scroll area.</param>
    private void DrawChapter(Chapter chapter, float x, float width, float size, float top, float bottom)
    {
        if (chapter.WrappedWidth != width || chapter.WrappedSize != size)
        {
            // An empty line parts each paragraph from the next.
            chapter.Lines = [.. chapter.Text.Split('\n')
                .SelectMany((paragraph, index) => (index > 0 ? [string.Empty] : Array.Empty<string>())
                    .Concat(_font.Wrap(paragraph, size, width, int.MaxValue)))];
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
            if (opacity > 0 && line.Length > 0)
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
        _watercolorVignette.Dispose();
        _sprites.Dispose();
        _font.Dispose();
    }

    /// <summary>Defines the intro's source, styling and speech settings.</summary>
    private sealed record IntroSettings(string Script, string Font, string SkipText,
        Color BackgroundColor, Color TextColor, Color HeadingColor, string Voice, string Pronunciations,
        float ParagraphPauseSeconds, string EastWatercolor, string WellWatercolor, float WatercolorFadeSeconds,
        float WatercolorVignetteOpacity = 0.76f);

    /// <summary>Holds a chapter's script, prepared speech and wrapped display lines.</summary>
    private sealed class Chapter(string text, Task<byte[]> narration)
    {
        /// <summary>The chapter's words as the script has them.</summary>
        public string Text { get; } = text;

        /// <summary>The chapter read aloud, as 16-bit samples, made in the background.</summary>
        public Task<byte[]> Narration { get; } = narration;

        /// <summary>The words wrapped into lines for the width and size they were last wrapped at.</summary>
        public List<string> Lines { get; set; } = [];

        /// <summary>The width the lines were wrapped to.</summary>
        public float WrappedWidth { get; set; }

        /// <summary>The text size the lines were wrapped at.</summary>
        public float WrappedSize { get; set; }
    }
}
