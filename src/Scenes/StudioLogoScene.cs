// 261208_code
// 261208_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// Shows still images silently, one after another, before the next screen. Each image is held for a few seconds,
/// then slides off to the left while the next slides in from the right.
/// </summary>
internal sealed class StudioLogoScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly Func<IScene> _next;
    private readonly StudioLogoSettings _settings;
    private readonly Texture2D[] _images;
    private readonly Color[] _backgrounds;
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
        _settings = data.Load<StudioLogoSettings>("Game/StudioLogo/StudioLogo.json");
        if (_settings.Images.Length == 0)
            throw new InvalidDataException(data.AssetPath("Game/StudioLogo/StudioLogo.json") + " needs at least one image.");

        _images = [.. _settings.Images.Select(file => data.LoadTexture(device, file))];
        // Every image sits on the first image's background, so the screens match.
        var corner = new Color[1];
        _images[0].GetData(0, new Rectangle(0, 0, 1, 1), corner, 0, 1);
        _backgrounds = [.. _images.Select(_ => _settings.BackgroundColor ?? corner[0])];
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    private double Hold => _settings.HoldSeconds;

    private double Slide => Math.Max(0.0001, _settings.SlideSeconds);

    /// <summary>The length of one image's turn: its hold, then the slide to the next one.</summary>
    private double Step => Hold + Slide;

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
                    _time = TimeSpan.FromSeconds(ImageShown * Step + Hold);
                    break;
                case "next":
                    return _next();
            }
        }

        _time += elapsed;
        double total = Step * (_images.Length - 1) + Hold;
        return _time.TotalSeconds >= total ? _next() : this;
    }

    /// <summary>The place of the image on screen, or of the one sliding off.</summary>
    private int ImageShown => Math.Min(_images.Length - 1, (int)(_time.TotalSeconds / Step));

    // Acts on the hotspot under the pointer, if one is on the image held on screen, and gives its action.
    private string? ClickedHotspot(Point pointer)
    {
        double into = _time.TotalSeconds % Step;
        int index = ImageShown;
        if (index < _images.Length - 1 && into > Hold)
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
        double into = _time.TotalSeconds - index * Step;
        double slide = index < _images.Length - 1 ? Math.Clamp((into - Hold) / Slide, 0, 1) : 0;
        double eased = slide * slide * (3 - 2 * slide);
        int shift = (int)Math.Round(eased * view.Width);

        _device.Clear(_backgrounds[index]);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        DrawPanel(index, -shift, view);
        if (slide > 0)
            DrawPanel(index + 1, view.Width - shift, view);
        _sprites.End();
    }

    private void DrawPanel(int index, int left, Rectangle view)
    {
        _sprites.Draw(_pixel, new Rectangle(left, 0, view.Width, view.Height), _backgrounds[index]);
        _sprites.Draw(_images[index], ImageArea(index, left, view), Color.White);
    }

    // The image as large as fits the screen, centred on a panel whose left edge is given.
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
        _sprites.Dispose();
        _pixel.Dispose();
    }
}
