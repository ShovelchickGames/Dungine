// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// Shows still images silently, one after another, before the next screen. Each image is held for a few seconds,
/// then slides off to the left while the next slides in from the right. One image may carry a wordmark that
/// morphs its wording and colour while it is held.
/// </summary>
internal sealed class StudioLogoScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly Func<IScene> _next;
    private readonly StudioLogoSettings _settings;
    private readonly Texture2D[] _images;
    private readonly Color[] _backgrounds;
    private readonly double[] _holds;
    private readonly double[] _starts;
    private readonly UiFont? _wordmarkFont;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private TimeSpan _time;

    /// <summary>Loads the images.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="next">Makes the screen that follows.</param>
    /// <exception cref="InvalidDataException">No images are listed.</exception>
    public StudioLogoScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _data = data;
        _next = next;
        _settings = data.Load<StudioLogoSettings>(StudioLogoSettings.File);
        if (_settings.Images.Length == 0)
            throw new InvalidDataException(data.AssetPath(StudioLogoSettings.File) + " needs at least one image.");

        _images = [.. _settings.Images.Select(file => data.LoadTexture(device, file))];
        // Every image sits on the first image's background, so the screens match.
        var corner = new Color[1];
        _images[0].GetData(0, new Rectangle(0, 0, 1, 1), corner, 0, 1);
        _backgrounds = [.. _images.Select(_ => _settings.BackgroundColor ?? corner[0])];
        if (_settings.Wordmark is { } wordmark)
        {
            if (wordmark.Image < 0 || wordmark.Image >= _images.Length)
                throw new InvalidDataException(data.AssetPath(StudioLogoSettings.File) + " puts the wordmark on an image that is not listed.");

            _images[wordmark.Image] = InkMask(_images[wordmark.Image]);
            _wordmarkFont = new UiFont(device, data, wordmark.Font);
        }

        // Each image's hold, and when its turn starts: a slide follows every image but the last.
        _holds = [.. _images.Select((_, index) => _settings.Wordmark is { } mark && mark.Image == index
            ? mark.StartSeconds + mark.TransitionSeconds + mark.HoldSeconds
            : _settings.HoldSeconds)];
        _starts = new double[_images.Length];
        for (int index = 1; index < _starts.Length; index++)
            _starts[index] = _starts[index - 1] + _holds[index - 1] + Slide;
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>How long, in seconds, one image takes to slide to the next; never zero.</summary>
    private double Slide => Math.Max(0.0001, _settings.SlideSeconds);

    /// <summary>
    /// Turns a dark drawing on white into white "ink" whose opacity is the drawing's darkness, so any colour can be painted
    /// with it.
    /// </summary>
    /// <param name="picture">The drawing, which is disposed of.</param>
    /// <returns>The ink mask.</returns>
    private Texture2D InkMask(Texture2D picture)
    {
        var pixels = new Color[picture.Width * picture.Height];
        picture.GetData(pixels);
        for (int index = 0; index < pixels.Length; index++)
        {
            // Faint specks left by the image's compression are dropped so they do not show as a haze in colour.
            int darkness = 255 - pixels[index].R;
            byte opacity = darkness < 20 ? (byte)0 : (byte)darkness;
            pixels[index] = new Color(opacity, opacity, opacity, opacity);
        }

        var mask = new Texture2D(_device, picture.Width, picture.Height);
        mask.SetData(pixels);
        picture.Dispose();
        return mask;
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        if (input.SkipPressed)
            return _next();

        if (input.Clicked)
        {
            switch (ClickedHotspot(input.Pointer))
            {
                case "skip":
                    return _next();
                case "next" when ImageShown < _images.Length - 1:
                    // Starts the slide to the next image at once.
                    _time = TimeSpan.FromSeconds(_starts[ImageShown] + _holds[ImageShown]);
                    break;
                case "next":
                    return _next();
            }
        }

        _time += elapsed;
        double total = _starts[^1] + _holds[^1];
        return _time.TotalSeconds >= total ? _next() : this;
    }

    /// <summary>The place of the image on screen, or of the one sliding off.</summary>
    private int ImageShown
    {
        get
        {
            int shown = 0;
            while (shown < _images.Length - 1 && _time.TotalSeconds >= _starts[shown + 1])
                shown++;
            return shown;
        }
    }

    /// <summary>Finds the hotspot under the pointer, if one is on the image held on screen.</summary>
    /// <param name="pointer">The pointer, in window pixels.</param>
    /// <returns>The hotspot's action, or <see langword="null"/> if there is none there or the image is sliding.</returns>
    private string? ClickedHotspot(Point pointer)
    {
        int index = ImageShown;
        double into = _time.TotalSeconds - _starts[index];
        if (index < _images.Length - 1 && into > _holds[index])
            return null;

        Rectangle panel = ImageArea(index, 0, _device.Viewport.Bounds);
        string? action = HotspotAt(_settings.Hotspots, index, panel, _images[index].Width, _images[index].Height, pointer);
        switch (action)
        {
            case "debug" when _data.EnableDebugMode():
                _data.Announcer.Say(_settings.Announcements.Debug);
                break;
            case "design" when _data.EnableDesignMode():
                _data.Announcer.Say(_settings.Announcements.Design);
                break;
        }

        return action;
    }

    /// <summary>Finds the action of the hotspot of an image under a point.</summary>
    /// <param name="hotspots">The hotspots, in pixels of the images' files.</param>
    /// <param name="image">The place of the image shown.</param>
    /// <param name="area">Where the image is drawn on the screen.</param>
    /// <param name="width">The width of the image's file.</param>
    /// <param name="height">The height of the image's file.</param>
    /// <param name="point">The point on the screen.</param>
    /// <returns>The action, or <see langword="null"/> if the point is on no hotspot.</returns>
    public static string? HotspotAt(StudioLogoHotspot[] hotspots, int image, Rectangle area, int width, int height, Point point)
    {
        if (!area.Contains(point))
            return null;

        float x = (point.X - area.X) * (float)width / area.Width, y = (point.Y - area.Y) * (float)height / area.Height;
        return hotspots.FirstOrDefault(spot => spot.Image == image && x >= spot.X && x < spot.X + spot.Width && y >= spot.Y && y < spot.Y + spot.Height)?.Action;
    }

    /// <inheritdoc/>
    public void Pause()
    {
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Rectangle view = _device.Viewport.Bounds;
        int index = ImageShown;
        double into = _time.TotalSeconds - _starts[index];
        double slide = index < _images.Length - 1 ? Math.Clamp((into - _holds[index]) / Slide, 0, 1) : 0;
        double eased = slide * slide * (3 - 2 * slide);
        int shift = (int)Math.Round(eased * view.Width);

        _device.Clear(_backgrounds[index]);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        DrawPanel(index, -shift, view, into);
        if (slide > 0)
            DrawPanel(index + 1, view.Width - shift, view, 0);
        _sprites.End();
        DrawWordmark(index, -shift, view, into);
        if (slide > 0)
            DrawWordmark(index + 1, view.Width - shift, view, 0);
    }

    /// <summary>Draws the panel of an image, at a time into that image's turn.</summary>
    /// <param name="index">The image.</param>
    /// <param name="left">The panel's left edge, in window pixels.</param>
    /// <param name="view">The window's area.</param>
    /// <param name="into">The seconds since the image's turn began.</param>
    private void DrawPanel(int index, int left, Rectangle view, double into)
    {
        _sprites.Draw(_pixel, new Rectangle(left, 0, view.Width, view.Height), _backgrounds[index]);
        bool inked = _settings.Wordmark is { } mark && mark.Image == index;
        _sprites.Draw(_images[index], ImageArea(index, left, view), inked ? Ink(into) : Color.White);
    }

    /// <summary>Tells how far the wordmark's change has come, from 0 to 1, with eased ends.</summary>
    /// <param name="into">The seconds since the wordmark's image's turn began.</param>
    /// <returns>The change.</returns>
    private float Change(double into)
    {
        StudioLogoWordmark mark = _settings.Wordmark!;
        float linear = mark.TransitionSeconds <= 0
            ? (into >= mark.StartSeconds ? 1 : 0)
            : (float)Math.Clamp((into - mark.StartSeconds) / mark.TransitionSeconds, 0, 1);
        return linear * linear * (3 - 2 * linear);
    }

    /// <summary>Gives the colour of the drawing and the text, which reaches its final colour as the change completes.</summary>
    /// <param name="into">The seconds since the wordmark's image's turn began.</param>
    /// <returns>The colour.</returns>
    private Color Ink(double into)
    {
        StudioLogoWordmark mark = _settings.Wordmark!;
        return Color.Lerp(mark.InkColor, mark.ToColor, Change(into));
    }

    /// <summary>
    /// Draws the wordmark, if it belongs to this image: letter by letter, the old wording fading into the new, the line
    /// kept centred.
    /// </summary>
    /// <param name="index">The image.</param>
    /// <param name="left">The panel's left edge, in window pixels.</param>
    /// <param name="view">The window's area.</param>
    /// <param name="into">The seconds since the image's turn began.</param>
    private void DrawWordmark(int index, int left, Rectangle view, double into)
    {
        if (_settings.Wordmark is not { } mark || mark.Image != index)
            return;

        Rectangle area = ImageArea(index, left, view);
        float scale = area.Width / (float)_images[index].Width;
        float size = mark.Size * scale;
        float change = Change(into);
        string from = mark.From, to = mark.To;

        // Each position holds one letter of the old wording and one of the new; the slot is as wide as the mix of the two.
        int slots = Math.Max(from.Length, to.Length);
        var widths = new float[slots];
        float total = 0;
        for (int slot = 0; slot < slots; slot++)
        {
            float oldWidth = slot < from.Length ? _wordmarkFont!.Width(from[slot].ToString(), size) : 0;
            float newWidth = slot < to.Length ? _wordmarkFont!.Width(to[slot].ToString(), size) : 0;
            widths[slot] = MathHelper.Lerp(oldWidth, newWidth, change);
            total += widths[slot];
        }

        Color ink = Ink(into);
        float x = area.X + mark.X * scale - total / 2;
        float y = area.Y + mark.Y * scale;
        _sprites.Begin();
        for (int slot = 0; slot < slots; slot++)
        {
            float middle = x + widths[slot] / 2;
            char? before = slot < from.Length ? from[slot] : null;
            char? after = slot < to.Length ? to[slot] : null;
            if (before == after)
            {
                DrawLetter(before!.Value, middle, y, size, ink);
                x += widths[slot];
                continue;
            }

            if (before is { } old)
                DrawLetter(old, middle, y, size, ink * (1 - change));
            if (after is { } next)
                DrawLetter(next, middle, y, size, ink * change);
            x += widths[slot];
        }

        _sprites.End();
    }

    /// <summary>Draws one letter of the wordmark, centred on a place across.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="middle">Its middle across, in window pixels.</param>
    /// <param name="y">Its line, in window pixels.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The colour.</param>
    private void DrawLetter(char letter, float middle, float y, float size, Color color) =>
        _wordmarkFont!.DrawMiddle(_sprites, letter.ToString(), new Vector2(middle, y), size, color);

    /// <summary>Finds where an image goes: as large as fits the screen, centred on a panel whose left edge is given.</summary>
    /// <param name="index">The image.</param>
    /// <param name="left">The panel's left edge, in window pixels.</param>
    /// <param name="view">The window's area.</param>
    /// <returns>The image's area.</returns>
    private Rectangle ImageArea(int index, int left, Rectangle view)
    {
        Texture2D image = _images[index];
        float scale = Math.Min((float)view.Width / image.Width, (float)view.Height / image.Height);
        int width = (int)MathF.Round(image.Width * scale);
        int height = (int)MathF.Round(image.Height * scale);
        return new Rectangle(left + (view.Width - width) / 2, (view.Height - height) / 2, width, height);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D image in _images)
            image.Dispose();
        _wordmarkFont?.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
    }
}
