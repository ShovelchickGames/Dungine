// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// The dungeon's Options button, at the bottom of the left column, and the window it opens in the middle of the game
/// window: half its size, with a tick box for smooth movement and a Close button. While the window is open nothing
/// behind it can be clicked and the party does not move.
/// </summary>
internal sealed partial class DungeonScene
{
    private bool _optionsOpen;
    // Whether steps and turns are animated: the player's choice if they have made one, otherwise the settings'.
    private bool _smooth;
    private PlayerPreferences _preferences = null!;

    /// <summary>Reads whether the player has chosen smooth movement before, and starts from that or the settings.</summary>
    private void StartOptions()
    {
        _preferences = PlayerPreferences.LoadAll(PlayerPreferences.PathIn(_data.Load<GameSettings>("Game/Game.json").PreferencesFolder));
        _smooth = _preferences.SmoothMovement ?? _movement.Mode == DungeonMovementMode.Smooth;
    }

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

    // The window's parts, from its own area: the tick box row, and the Close button.
    private static Rectangle ToggleRow(Rectangle window) => new(window.X + window.Width / 10, window.Y + window.Height * 3 / 10, window.Width * 8 / 10, window.Height / 6);

    private static Rectangle CloseButton(Rectangle window)
    {
        int width = window.Width * 3 / 10, height = window.Height / 6;
        return new Rectangle(window.Center.X - width / 2, window.Bottom - height - window.Height / 12, width, height);
    }

    /// <summary>Opens the window from its button and handles a click on the tick box or Close; nothing behind the window gets a click.</summary>
    /// <param name="input">This update's input.</param>
    /// <returns><see langword="true"/> if the window is open or the click was on its button, so the rest of the screen should ignore the input.</returns>
    private bool UpdateOptions(SceneInput input)
    {
        _pointer = input.Pointer;
        if (!input.Clicked)
            return _optionsOpen;

        Point click = Vector2.Transform(input.Pointer.ToVector2(), Matrix.Invert(DesignToScreen)).ToPoint();
        if (!_optionsOpen)
        {
            if (!OptionsButtonArea.Contains(click))
                return false;

            _optionsOpen = true;
            return true;
        }

        Rectangle window = OptionsWindowArea;
        if (CloseButton(window).Contains(click))
            _optionsOpen = false;
        else if (ToggleRow(window).Contains(click))
            SetSmooth(!_smooth);
        return true;
    }

    /// <summary>Turns smooth movement on or off, and keeps the choice for the next time the game runs.</summary>
    /// <param name="smooth">Whether steps and turns are animated.</param>
    private void SetSmooth(bool smooth)
    {
        _smooth = smooth;
        _motion = null;
        _queuedMove = null;
        _preferences.SmoothMovement = smooth;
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

        // The tick box and its words.
        Rectangle row = ToggleRow(window);
        int box = row.Height * 2 / 3;
        var tick = new Rectangle(row.X, row.Center.Y - box / 2, box, box);
        bool overRow = row.Contains(pointer);
        _rounded.Fill(_sprites, tick, 6, _smooth ? buttons.ActiveColor : buttons.Color);
        _rounded.Outline(_sprites, tick, 6, 2, overRow ? buttons.HoverColor : _settings.PanelBorderColor);
        if (_smooth)
        {
            int mark = box / 4;
            _rounded.Fill(_sprites, new Rectangle(tick.X + mark, tick.Y + mark, box - 2 * mark, box - 2 * mark), 4, buttons.IconColor);
        }

        float textSize = row.Height * 0.55f;
        _font.DrawLeft(_sprites, options.SmoothMovement, new Vector2(tick.Right + box / 2f, row.Center.Y - _font.LineHeightFraction * textSize / 2),
            textSize, buttons.IconColor, row.Right - tick.Right - box / 2f);

        Rectangle close = CloseButton(window);
        _rounded.Fill(_sprites, close, 8, buttons.Color);
        _rounded.Outline(_sprites, close, 8, 2, close.Contains(pointer) ? buttons.HoverColor : _settings.PanelBorderColor);
        _font.DrawMiddle(_sprites, options.Close.ToUpperInvariant(), close.Center.ToVector2(), close.Height * 0.4f, buttons.IconColor, close.Width - 16);
    }

    // A picture of three sliders: a line with a knob on it, three times.
    private void DrawSlidersPicture(Rectangle area, Color color)
    {
        int line = Math.Max(2, area.Height / 12);
        float[] knobs = [0.7f, 0.3f, 0.55f];
        for (int i = 0; i < 3; i++)
        {
            int y = area.Y + area.Height * (2 * i + 1) / 6;
            _rounded.Fill(_sprites, new Rectangle(area.X, y - line / 2, area.Width, line), 0, color);
            int knob = area.Height / 4;
            _rounded.Fill(_sprites, new Rectangle(area.X + (int)((area.Width - knob) * knobs[i]), y - knob / 2, knob, knob), 3, color);
        }
    }
}
