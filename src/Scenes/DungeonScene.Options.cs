// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// The dungeon's Options button, at the bottom of the left column, and the window it opens in the middle of the game
/// window: half its size, with a slider that sets the graphics style and a Close button. While the window is open nothing
/// behind it can be clicked and the party does not move.
/// </summary>
internal sealed partial class DungeonScene
{
    private bool _optionsOpen;
    private bool _draggingStyle;
    // How the view is animated: the stop of the Options slider the player chose, or the settings' default one.
    private DungeonStyle _style = new("", 60, true, false);
    private PlayerPreferences _preferences = null!;
    // The animation time the view is drawn at: the time rounded down to the style's frame rate.
    private double _frameTime;

    /// <summary>Reads the style the player chose before, or takes the settings' default.</summary>
    private void StartOptions()
    {
        _preferences = PlayerPreferences.LoadAll(PlayerPreferences.PathIn(_data.Load<GameSettings>(GameSettings.File).PreferencesFolder));
        _style = _settings.Overlays.Options.StyleNamed(_preferences.DungeonStyle);
    }

    /// <summary>Rounds a time down to a whole frame of the style's frame rate, so what is animated changes only that often.</summary>
    /// <param name="seconds">The time.</param>
    private double Sample(double seconds) => Math.Floor(seconds * _style.FramesPerSecond) / _style.FramesPerSecond;

    /// <summary>The Options button's area in design pixels.</summary>
    private Rectangle OptionsButtonArea => _settings.Overlays.Buttons.BottomArea(_settings.DesignHeight);

    /// <summary>The Options window's area in design pixels: the middle of the game window, a part of its size.</summary>
    private Rectangle OptionsWindowArea
    {
        get
        {
            float fraction = _settings.Overlays.Options.WindowFraction;
            Viewport view = _device.Viewport;
            var window = new Vector2(view.Width * fraction, view.Height * fraction);
            Matrix toDesign = Matrix.Invert(DesignToScreen);
            Vector2 topLeft = Vector2.Transform(new Vector2((view.Width - window.X) / 2, (view.Height - window.Y) / 2), toDesign);
            Vector2 size = window / DesignToScreen.M11;
            return new Rectangle((int)MathF.Round(topLeft.X), (int)MathF.Round(topLeft.Y), (int)MathF.Round(size.X), (int)MathF.Round(size.Y));
        }
    }

    /// <summary>Finds the slider's row of the Options window: its words, track and stop names.</summary>
    /// <param name="window">The window's area.</param>
    /// <returns>The row's area.</returns>
    private static Rectangle SliderRow(Rectangle window) => new(window.X + window.Width / 10, window.Y + window.Height * 22 / 100, window.Width * 8 / 10, window.Height * 40 / 100);

    /// <summary>Finds the track the knob runs along, from the first stop to the last.</summary>
    /// <param name="window">The window's area.</param>
    /// <returns>The track's ends across and its height down.</returns>
    private static (int Left, int Right, int Y) SliderTrack(Rectangle window)
    {
        Rectangle row = SliderRow(window);
        int inset = row.Width / 8;
        return (row.X + inset, row.Right - inset, row.Y + row.Height * 55 / 100);
    }

    /// <summary>Finds the Close button of the Options window.</summary>
    /// <param name="window">The window's area.</param>
    /// <returns>The button's area.</returns>
    private static Rectangle CloseButton(Rectangle window)
    {
        int width = window.Width * 3 / 10, height = window.Height / 6;
        return new Rectangle(window.Center.X - width / 2, window.Bottom - height - window.Height / 12, width, height);
    }

    /// <summary>Finds the place of a stop along the track.</summary>
    /// <param name="window">The window's area.</param>
    /// <param name="stop">The stop, from 0 at the left.</param>
    /// <returns>Its place across, in design pixels.</returns>
    private int StopX(Rectangle window, int stop)
    {
        (int left, int right, _) = SliderTrack(window);
        return left + (right - left) * stop / (_settings.Overlays.Options.Styles.Length - 1);
    }

    /// <summary>Takes the stop nearest to a place across the track.</summary>
    /// <param name="window">The window's area.</param>
    /// <param name="x">The place across, in design pixels.</param>
    private void ChooseStopAt(Rectangle window, int x)
    {
        DungeonStyle[] styles = _settings.Overlays.Options.Styles;
        (int left, int right, _) = SliderTrack(window);
        int stop = (int)MathF.Round(Math.Clamp((x - left) / (float)(right - left), 0, 1) * (styles.Length - 1));
        if (styles[stop] != _style)
            SetStyle(styles[stop]);
    }

    /// <summary>Opens the window from its button, and handles the slider and Close; nothing behind the window gets a click.</summary>
    /// <param name="input">This update's input.</param>
    /// <returns><see langword="true"/> if the window is open or the click was on its button, so the rest of the screen should ignore the input.</returns>
    private bool UpdateOptions(SceneInput input)
    {
        _pointer = input.Pointer;
        if (!input.Held && !input.Clicked)
            _draggingStyle = false;
        Point point = Vector2.Transform(input.Pointer.ToVector2(), Matrix.Invert(DesignToScreen)).ToPoint();
        if (_optionsOpen && _draggingStyle && input.Held)
        {
            ChooseStopAt(OptionsWindowArea, point.X);
            return true;
        }

        if (!input.Clicked)
            return _optionsOpen;

        if (!_optionsOpen)
        {
            if (!OptionsButtonArea.Contains(point))
                return false;

            _optionsOpen = true;
            return true;
        }

        Rectangle window = OptionsWindowArea;
        if (CloseButton(window).Contains(point))
        {
            _optionsOpen = false;
        }
        else if (SliderRow(window) is var row && new Rectangle(row.X, row.Y + row.Height * 25 / 100, row.Width, row.Height * 75 / 100).Contains(point))
        {
            _draggingStyle = true;
            ChooseStopAt(window, point.X);
        }

        return true;
    }

    /// <summary>Takes a graphics style, and keeps the choice for the next time the game runs.</summary>
    /// <param name="style">The stop of the slider.</param>
    private void SetStyle(DungeonStyle style)
    {
        _style = style;
        // A move or door swing under way ends at once, and the torches are looked at afresh.
        _motion = null;
        _queuedMove = null;
        _drawnArea = Rectangle.Empty;
        _preferences.DungeonStyle = style.Name;
        _preferences.Save();
    }

    /// <summary>Draws the Options button and, when it is open, the window over everything else, in design pixels.</summary>
    private void DrawOptions()
    {
        DungeonOptionsSettings options = _settings.Overlays.Options;
        DungeonOverlayButtons buttons = _settings.Overlays.Buttons;
        Rectangle button = OptionsButtonArea;
        Matrix toDesign = Matrix.Invert(DesignToScreen);
        Point pointer = Vector2.Transform(_pointer.ToVector2(), toDesign).ToPoint();
        _rounded.Fill(_sprites, button, 8, _optionsOpen ? buttons.ActiveColor : buttons.Color);
        _rounded.Outline(_sprites, button, 8, 2, button.Contains(pointer) && !_optionsOpen ? buttons.HoverColor : _settings.PanelBorderColor);
        DrawSlidersPicture(new Rectangle(button.X + button.Width / 5, button.Y + button.Width / 5, button.Width * 3 / 5, button.Height * 3 / 5 - button.Height / 8), buttons.IconColor);
        _font.DrawMiddle(_sprites, options.Button.ToUpperInvariant(), new Vector2(button.Center.X, button.Bottom - button.Height / 9f),
            button.Height / 8f, buttons.IconColor, button.Width - 8);

        if (!_optionsOpen)
            return;

        Viewport view = _device.Viewport;
        Vector2 dimTopLeft = Vector2.Transform(Vector2.Zero, toDesign), dimBottomRight = Vector2.Transform(new Vector2(view.Width, view.Height), toDesign);
        _rounded.Fill(_sprites, new Rectangle((int)dimTopLeft.X - 2, (int)dimTopLeft.Y - 2, (int)(dimBottomRight.X - dimTopLeft.X) + 4, (int)(dimBottomRight.Y - dimTopLeft.Y) + 4),
            0, Color.Black * options.DimOpacity);

        Rectangle window = OptionsWindowArea;
        _rounded.Fill(_sprites, window, 14, _settings.PanelColor);
        _rounded.Outline(_sprites, window, 14, 3, _settings.PanelBorderColor);
        _font.DrawMiddle(_sprites, options.Title.ToUpperInvariant(), new Vector2(window.Center.X, window.Y + window.Height / 9f),
            window.Height / 9f, buttons.IconColor, window.Width - 40);

        // The slider: its words, a track with a notch at each stop, a knob on the chosen one, and each stop's name.
        Rectangle row = SliderRow(window);
        float textSize = row.Height * 0.2f;
        _font.DrawLeft(_sprites, options.StyleLabel, new Vector2(row.X, row.Y), textSize, buttons.IconColor, row.Width);
        (int left, int right, int trackY) = SliderTrack(window);
        int thickness = Math.Max(4, row.Height / 24);
        _rounded.Fill(_sprites, new Rectangle(left, trackY - thickness / 2, right - left, thickness), thickness / 2, _settings.PanelBorderColor);
        int knob = row.Height / 5;
        for (int stop = 0; stop < options.Styles.Length; stop++)
        {
            int x = StopX(window, stop);
            bool chosen = options.Styles[stop] == _style;
            _rounded.Fill(_sprites, new Rectangle(x - thickness / 2, trackY - knob / 3, thickness, knob * 2 / 3), 0, _settings.PanelBorderColor);
            _font.DrawCentred(_sprites, options.Styles[stop].Name, new Vector2(x, trackY + knob * 1.1f + textSize * 0.4f), textSize * 0.9f,
                chosen ? buttons.IconColor : buttons.IconColor * 0.6f, (right - left) / (options.Styles.Length - 1) - 10);
            if (chosen)
            {
                var knobArea = new Rectangle(x - knob / 2, trackY - knob / 2, knob, knob);
                _rounded.Fill(_sprites, knobArea, knob / 2, buttons.HoverColor);
                _rounded.Outline(_sprites, knobArea, knob / 2, 2, buttons.IconColor);
            }
        }

        Rectangle close = CloseButton(window);
        _rounded.Fill(_sprites, close, 8, buttons.Color);
        _rounded.Outline(_sprites, close, 8, 2, close.Contains(pointer) ? buttons.HoverColor : _settings.PanelBorderColor);
        _font.DrawMiddle(_sprites, options.Close.ToUpperInvariant(), close.Center.ToVector2(), close.Height * 0.4f, buttons.IconColor, close.Width - 16);
    }

    /// <summary>Draws a picture of three sliders: a line with a knob on it, three times.</summary>
    /// <param name="area">Where, in design pixels.</param>
    /// <param name="color">The colour.</param>
    private void DrawSlidersPicture(Rectangle area, Color color)
    {
        int line = Math.Max(2, area.Height / 12);
        ReadOnlySpan<float> knobs = [0.7f, 0.3f, 0.55f];
        for (int i = 0; i < 3; i++)
        {
            int y = area.Y + area.Height * (2 * i + 1) / 6;
            _rounded.Fill(_sprites, new Rectangle(area.X, y - line / 2, area.Width, line), 0, color);
            int knob = area.Height / 4;
            _rounded.Fill(_sprites, new Rectangle(area.X + (int)((area.Width - knob) * knobs[i]), y - knob / 2, knob, knob), 3, color);
        }
    }
}
