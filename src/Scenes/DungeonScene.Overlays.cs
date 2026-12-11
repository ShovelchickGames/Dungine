// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// The dungeon's overlays: the map in the view's upper-right corner and the messages in its upper-left, each switched
/// on and off by a button in the column to the left of the view. Both are drawn transparent, over the view.
/// </summary>
internal sealed partial class DungeonScene
{
    // The buttons in the order they stack: the map, then the messages.
    private const int MapButton = 0, MessagesButton = 1;

    private bool _showMap;
    private bool _showMessages;
    private Point _pointer;
    // The floor's name is drawn above these, newest last.
    private readonly List<string> _messages = [];

    /// <summary>Takes the overlays' first state from the settings.</summary>
    private void StartOverlays()
    {
        _showMap = _settings.ShowMap;
        _showMessages = _settings.Overlays.ShowMessages;
    }

    /// <summary>Adds a line to the bottom of the messages; the oldest drop off the top.</summary>
    /// <param name="message">The line; an empty one is not added.</param>
    private void Say(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        _messages.Add(message);
        if (_messages.Count > _settings.Overlays.Messages.Lines)
            _messages.RemoveAt(0);
    }

    /// <summary>Tells whether a blocked step would have gone through if the party held every key: whether a lock stopped it.</summary>
    /// <param name="before">Where the party stood.</param>
    /// <param name="move">The step it tried.</param>
    /// <returns><see langword="true"/> if a key would have opened the way.</returns>
    private bool WouldOpenWithoutKey(DungeonPosition before, DungeonMove move)
    {
        HashSet<DungeonPoint> all = [.. _floor.KeyLinks.Select(link => link.Key)];
        return before.Apply(_floor, move, all) is { Blocked: false };
    }

    /// <summary>Notes a step that a wall or a locked door stopped.</summary>
    /// <param name="before">Where the party stood.</param>
    /// <param name="move">The step it tried.</param>
    private void SayBlocked(DungeonPosition before, DungeonMove move) =>
        Say(WouldOpenWithoutKey(before, move) ? _settings.Overlays.Text.Locked : _settings.Overlays.Text.Bump);

    /// <summary>Remembers where the pointer is and flips the overlay whose button is clicked.</summary>
    /// <param name="input">This update's input.</param>
    private void UpdateOverlays(SceneInput input)
    {
        _pointer = input.Pointer;
        if (!input.Clicked)
            return;

        if (ButtonArea(MapButton).Contains(input.Pointer))
            _showMap = !_showMap;
        else if (ButtonArea(MessagesButton).Contains(input.Pointer))
            _showMessages = !_showMessages;
    }

    /// <summary>A button's area in the window, from its place in the design area.</summary>
    /// <param name="index">The button's place from the top.</param>
    private Rectangle ButtonArea(int index)
    {
        Rectangle design = _settings.Overlays.Buttons.AreaOf(index);
        Vector2 corner = Vector2.Transform(new Vector2(design.X, design.Y), DesignToScreen);
        float scale = DesignToScreen.M11;
        return new Rectangle((int)corner.X, (int)corner.Y, (int)(design.Width * scale), (int)(design.Height * scale));
    }

    /// <summary>Draws the buttons and whichever overlays are on, in design pixels.</summary>
    private void DrawOverlays()
    {
        if (_showMap)
            DrawMap();
        if (_showMessages)
            DrawMessages();
        DrawOverlayButton(MapButton, _showMap);
        DrawOverlayButton(MessagesButton, _showMessages);
    }

    /// <summary>Draws one button, lit when its overlay is on, with its picture.</summary>
    /// <param name="index">The button's place from the top.</param>
    /// <param name="on">Whether its overlay shows.</param>
    private void DrawOverlayButton(int index, bool on)
    {
        DungeonOverlayButtons buttons = _settings.Overlays.Buttons;
        Rectangle area = buttons.AreaOf(index);
        _rounded.Fill(_sprites, area, 8, on ? buttons.ActiveColor : buttons.Color);
        bool hovered = ButtonArea(index).Contains(_pointer);
        _rounded.Outline(_sprites, area, 8, 2, hovered ? buttons.HoverColor : _settings.PanelBorderColor);

        int inner = area.Width / 5;
        var picture = new Rectangle(area.X + inner, area.Y + inner, area.Width - 2 * inner, area.Height - 2 * inner - area.Height / 8);
        if (index == MapButton)
            DrawMapPicture(picture, buttons.IconColor);
        else
            DrawSpeechPicture(picture, buttons.IconColor);

        string name = index == MapButton ? _settings.Overlays.Text.MapButton : _settings.Overlays.Text.MessagesButton;
        _font.DrawMiddle(_sprites, name.ToUpperInvariant(), new Vector2(area.Center.X, area.Bottom - area.Height / 9f),
            area.Height / 8f, buttons.IconColor, area.Width - 8);
    }

    /// <summary>The cells of the path the map button's picture shows, on a grid of four by four.</summary>
    private static readonly (int X, int Y)[] MapPicturePath = [(0, 0), (1, 0), (1, 1), (1, 2), (2, 2), (3, 2), (3, 3)];

    /// <summary>Draws a tiny map: a square of cells with a path of open ones.</summary>
    /// <param name="area">Where, in design pixels.</param>
    /// <param name="color">The colour.</param>
    private void DrawMapPicture(Rectangle area, Color color)
    {
        _rounded.Outline(_sprites, area, 3, 2, color);
        int cell = area.Width / 4;
        foreach ((int x, int y) in MapPicturePath)
            _rounded.Fill(_sprites, new Rectangle(area.X + x * cell + 1, area.Y + y * cell + 1, cell - 2, cell - 2), 0, color);
    }

    /// <summary>Draws a speech bubble with lines of words and a tail.</summary>
    /// <param name="area">Where, in design pixels.</param>
    /// <param name="color">The colour.</param>
    private void DrawSpeechPicture(Rectangle area, Color color)
    {
        var bubble = new Rectangle(area.X, area.Y, area.Width, area.Height * 3 / 4);
        _rounded.Outline(_sprites, bubble, 6, 2, color);
        int line = Math.Max(2, area.Height / 12);
        for (int i = 0; i < 3; i++)
            _rounded.Fill(_sprites, new Rectangle(bubble.X + bubble.Width / 6, bubble.Y + bubble.Height / 5 + i * (bubble.Height / 4),
                bubble.Width * (i == 2 ? 1 : 2) / 3, line), 0, color);
        _rounded.Fill(_sprites, new Rectangle(area.X + area.Width / 5, bubble.Bottom, line * 2, line * 2), 0, color);
    }

    /// <summary>Draws the floor's name and the latest messages, the newest at the bottom and brightest, over the view.</summary>
    private void DrawMessages()
    {
        DungeonMessageSettings messages = _settings.Overlays.Messages;
        float lineHeight = messages.TextSize * 1.5f;
        var area = new Rectangle(messages.X, messages.Y, messages.Width, (int)(lineHeight * (messages.Lines + 1) + 16));
        _rounded.Fill(_sprites, area, 6, _settings.PanelColor * messages.Opacity);
        _rounded.Outline(_sprites, area, 6, 2, _settings.PanelBorderColor * messages.Opacity);
        float left = area.X + 14, width = area.Width - 28;
        float top = area.Y + 8 + (lineHeight - _font.LineHeightFraction * messages.TextSize) / 2;
        _font.DrawLeft(_sprites, _floor.Name, new Vector2(left, top), messages.TextSize, messages.DimTextColor * messages.Opacity, width);
        int first = messages.Lines - _messages.Count;
        for (int i = 0; i < _messages.Count; i++)
        {
            Color color = i == _messages.Count - 1 ? messages.TextColor : messages.DimTextColor;
            _font.DrawLeft(_sprites, _messages[i], new Vector2(left, top + lineHeight * (first + i + 1)), messages.TextSize,
                color * messages.Opacity, width);
        }
    }
}
