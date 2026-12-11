// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// Drawing the map editor's panels: the list of mobs, the floor tabs and list, the controls, the options beside the
/// grid, and the boxes that ask.
/// </summary>
internal sealed partial class MapEditorScene
{
    /// <summary>Draws the list of mobs under a combat's box, the one picked marked and the row under the pointer lighter.</summary>
    private void DrawDropdown()
    {
        if (DropdownLayout() is not { } layout)
            return;

        _rounded.Fill(_sprites, layout.Panel, 0, _settings.PanelColor);
        string? picked = ShownMob();
        for (int i = 0; i < layout.Rows.Length; i++)
        {
            Rectangle row = layout.Rows[i];
            string id = i == 0 ? FloorOptions.RandomMob : _mobs[i - 1].Id;
            if (id == picked)
                _rounded.Fill(_sprites, row, 0, _settings.ButtonColor);
            else if (row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.HoverColor);

            float size = row.Height * _settings.PanelTextFraction;
            _font.DrawLeft(_sprites, MobLabel(id), new Vector2(row.X + 4, row.Center.Y - size * _font.LineHeightFraction / 2), size,
                _settings.TextColor, row.Width - 8);
        }

        _rounded.Outline(_sprites, layout.Panel, 0, 1, _settings.ButtonBorderColor);
    }

    /// <summary>Draws the floor bar: "+", the box showing the chosen floor, "-" and Save.</summary>
    private void DrawFloors()
    {
        if (_floors.Count == 0)
        {
            Rectangle column = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
            _font.DrawMiddle(_sprites, _settings.Text.NoFloorFiles, new Vector2(column.Center.X, WindowHeight * 0.05f),
                WindowHeight * _settings.LabelTextFraction, _settings.LeftColumnTextColor, column.Width);
            return;
        }

        (Rectangle plus, Rectangle box, Rectangle minus, Rectangle save) = FloorBar;
        DrawFloorStep(plus, _settings.Text.Insert, ChosenFloor is not null && FloorLibrary.HasRoom(_floors, _limits.MaxFloorNumber));
        DrawFloorStep(minus, _settings.Text.Remove, CanRemoveFloor);
        DrawReadyButton(save, _settings.Text.Save, _canSave);

        DrawFloorTabs();
        float size = ControlTextSize(box);
        _rounded.Fill(_sprites, box, 3, _floorsOpen ? _settings.ControlSelectedColor
            : !Asking && box.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor);
        string chosen = _floors.FirstOrDefault(floor => floor.File == _loadedFile) is { } shown ? FloorName(shown) : "";
        _controlFont.DrawMiddle(_sprites, chosen, box.Center.ToVector2(), size, _settings.ControlTextColor, box.Width - 6);
    }

    /// <summary>Draws the floor tabs: the floor on the grid lit, and "*" after a floor with unsaved changes.</summary>
    private void DrawFloorTabs()
    {
        FloorTabsLayout strip = FloorTabs;
        float size = ControlTextSize(FloorBar.Box);
        for (int i = 0; i < strip.Tabs.Length; i++)
        {
            Rectangle tab = strip.Tabs[i];
            FloorEntry entry = _floors[strip.First + i];
            Color fill = entry.File == _loadedFile ? _settings.ControlSelectedColor
                : !Asking && tab.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor;
            _rounded.Fill(_sprites, tab, 3, fill);
            string number = entry.Number > 0 ? entry.Number.ToString() : (strip.First + i + 1).ToString();
            _controlFont.DrawMiddle(_sprites, number + (_edits.IsChanged(entry.File) ? "*" : ""), tab.Center.ToVector2(), size,
                _settings.ControlTextColor, tab.Width - 4);
        }

        if (strip.Previous != Rectangle.Empty)
        {
            DrawFloorStep(strip.Previous, "<", LoadedFloorIndex > 0);
            DrawFloorStep(strip.Next, ">", LoadedFloorIndex < _floors.Count - 1);
        }
    }

    /// <summary>Draws the open list of floors over the left column.</summary>
    private void DrawFloorList()
    {
        float size = ControlTextSize(FloorBar.Box);
        FloorListLayout list = FloorList;
        _rounded.Fill(_sprites, list.Area, 0, _settings.ControlColor);
        if (list.LastFirstLine > 0)
        {
            _rounded.Fill(_sprites, list.Track, list.Track.Width / 2, _settings.ControlHoverColor);
            _rounded.Fill(_sprites, list.Thumb, list.Thumb.Width / 2, _settings.ControlScrollColor);
        }

        for (int i = 0; i < list.Rows.Length; i++)
        {
            Rectangle row = list.Rows[i];
            FloorEntry entry = _floors[list.FirstFloor + i];
            if (entry.File == _loadedFile)
                _rounded.Fill(_sprites, row, 0, _settings.ControlSelectedColor);
            else if (!Asking && row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.ControlHoverColor);

            _controlFont.DrawMiddle(_sprites, FloorName(entry), row.Center.ToVector2(), size, _settings.ControlTextColor, row.Width - 6);
        }

        _rounded.Outline(_sprites, list.Area, 0, 1, _settings.ControlSelectedColor);
    }

    /// <summary>The words for a floor: "Floor #", or the file's name when the file could not be read.</summary>
    /// <param name="entry">The floor.</param>
    /// <returns>The words.</returns>
    private string FloorTitle(FloorEntry entry) =>
        entry.Number > 0 ? _settings.Text.Floor.Replace("{0}", entry.Number.ToString()) : entry.Name;

    /// <summary>A floor's words in the box and the list: its title, with "*" after it while it has unsaved changes.</summary>
    /// <param name="entry">The floor.</param>
    /// <returns>The words.</returns>
    private string FloorName(FloorEntry entry) => FloorTitle(entry) + (_edits.IsChanged(entry.File) ? " *" : "");

    /// <summary>Draws the "+" or "-" button of the floor bar: a bold symbol that lights up under the pointer while the button works.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="symbol">The symbol.</param>
    /// <param name="enabled">Whether the button works.</param>
    private void DrawFloorStep(Rectangle button, string symbol, bool enabled)
    {
        FillControl(button, _settings.ControlColor, enabled ? _settings.ControlHoverColor : _settings.ControlColor);
        _font.DrawMiddle(_sprites, symbol, button.Center.ToVector2(), button.Height * _settings.StepSymbolFraction,
            _settings.ControlTextColor, button.Width);
    }

    /// <summary>Draws the Save or Close button: light green when it works, greyed out when it does not.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="words">The words on it.</param>
    /// <param name="enabled">Whether the button works.</param>
    private void DrawReadyButton(Rectangle button, string words, bool enabled)
    {
        if (enabled)
            DrawControl(button, words, _settings.ReadyColor, _settings.ReadyHoverColor, _settings.ReadyTextColor);
        else
            DrawControl(button, words, _settings.DisabledColor, _settings.DisabledColor, _settings.DisabledTextColor);
    }

    /// <summary>Draws a small control with its words in the middle.</summary>
    /// <param name="button">The control's area.</param>
    /// <param name="words">The words.</param>
    /// <param name="fill">The background.</param>
    /// <param name="hover">The background under the pointer.</param>
    /// <param name="text">The words' colour.</param>
    private void DrawControl(Rectangle button, string words, Color fill, Color hover, Color text)
    {
        FillControl(button, fill, hover);
        _controlFont.DrawMiddle(_sprites, words, button.Center.ToVector2(), ControlTextSize(button), text, button.Width - 6);
    }

    /// <summary>Fills a small control, in its hover colour under the pointer unless a question or the floor list is open.</summary>
    /// <param name="button">The control's area.</param>
    /// <param name="fill">The background.</param>
    /// <param name="hover">The background under the pointer.</param>
    private void FillControl(Rectangle button, Color fill, Color hover) =>
        _rounded.Fill(_sprites, button, 3, !Asking && !_floorsOpen && button.Contains(_pointer) ? hover : fill);

    /// <summary>The size of a control's words.</summary>
    /// <param name="control">The control's area.</param>
    /// <returns>The text size.</returns>
    private float ControlTextSize(Rectangle control) => control.Height * _settings.ControlTextFraction;

    /// <summary>Finds the tooltip key for a door style.</summary>
    /// <param name="style">The style under the pointer.</param>
    /// <returns>The key in the editor's tooltip settings.</returns>
    private static string DoorStyleTooltip(DungeonDoorStyle style) => style switch
    {
        DungeonDoorStyle.Oak => "doorStyleOak",
        DungeonDoorStyle.Steel => "doorStyleSteel",
        _ => "doorStyle1",
    };

    /// <summary>Draws the right column's heading and the line under it.</summary>
    private void DrawComponentsTitle()
    {
        (Rectangle title, Rectangle rule, _) = RightColumn;
        string heading = _component?.Icon is { } icon && _settings.Text.Tooltips.TryGetValue(icon.Key, out string? name)
            ? name : _settings.Text.Components;
        _font.DrawLeft(_sprites, heading, title.Location.ToVector2(), title.Height / _font.LineHeightFraction,
            _settings.LeftColumnTextColor, title.Width);
        _art.Rect(_sprites, rule, _settings.IconOutlineColor);
    }

    /// <summary>Draws the entrance's tick boxes and their words in the right column.</summary>
    /// <param name="editor">The floor.</param>
    private void DrawEntranceOptions(FloorEditor editor)
    {
        Rectangle[] boxes = EntranceBoxes;
        Rectangle body = RightColumn.Body;
        for (int i = 0; i < boxes.Length; i++)
        {
            Rectangle box = boxes[i];
            bool enabled = editor.IsOn((EntranceSetting)i);
            if (enabled)
                _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
            _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
            float size = box.Height * 0.85f;
            _controlFont.DrawLeft(_sprites, _settings.Text.EntranceOptions[i],
                new Vector2(box.Right + 8, box.Center.Y - size * _controlFont.LineHeightFraction / 2), size,
                _settings.LeftColumnTextColor, body.Right - box.Right - 8);
            if (enabled)
                DrawGlow(box);
        }
    }

    /// <summary>Draws the sides and style choices for visible two-way doors in the right column.</summary>
    private void DrawDoorOptions()
    {
        DoorOptionsLayout layout = DoorOptions;
        if (_editor is not { } editor || _selected is not { } cell)
            return;

        foreach (DoorStyleOptions row in layout.Styles)
        {
            Rectangle area = row.Area;
            _art.Rect(_sprites, area, _settings.GridColor);
            Texture2D sprite = row.Style switch
            {
                DungeonDoorStyle.Oak => _oakDoor,
                DungeonDoorStyle.Steel => _steelDoor,
                _ => _steelDoor,
            };
            Rectangle picture = area;
            picture.Inflate(-(_settings.IconBorderWidth + 3), -(_settings.IconBorderWidth + 3));
            _sprites.Draw(sprite, picture, Color.White);
            _rounded.Outline(_sprites, area, 0, _settings.IconBorderWidth, _settings.IconOutlineColor);

            bool stylePlaced = false;
            for (int i = 0; i < row.Boxes.Length; i++)
            {
                var side = (Facing)i;
                bool placed = editor.EdgeAt(cell.X, cell.Y, side) == DungeonEdge.Door
                    && !editor.IsHidden(cell.X, cell.Y, side) && editor.DoorStyleAt(cell.X, cell.Y, side) == row.Style;
                stylePlaced |= placed;
                Rectangle box = row.Boxes[i];
                if (placed)
                    _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
                _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
                _font.DrawMiddle(_sprites, _settings.Text.Sides[i], box.Center.ToVector2(), box.Height * 0.6f,
                    _settings.LeftColumnTextColor, box.Width);
                if (placed)
                    DrawGlow(box);
            }

            if (stylePlaced)
                DrawGlow(area);
        }

        if (DoorFace is not { } face)
            return;

        DoorDetails details = editor.DetailsAt(face);
        float size = InfoTextSize;
        _font.DrawLeft(_sprites, $"Door face · {_settings.Text.Sides[(int)face.Side]}",
            new Vector2(layout.LeftTorch.X, layout.LeftTorch.Y - 24), size, _settings.LeftColumnTextColor, layout.Area.Width);
        DrawTorchCheck(layout.LeftTorch, "Left torch", details.LeftTorch);
        DrawTorchCheck(layout.RightTorch, "Right torch", details.RightTorch);
        DrawTorchCheck(layout.Inward, "Opens inward", details.Opens == DoorDetails.Inward);
        DrawTorchCheck(layout.Outward, "Opens outward", details.Opens == DoorDetails.Outward);
        DrawField(layout.Writing, "Door writing", details.Text, DoorWritingField);
        DrawField(layout.Ink, "Writing color", details.Ink, DoorInkField);

        void DrawTorchCheck(Rectangle area, string text, bool on)
        {
            var box = new Rectangle(area.X, area.Y, area.Height, area.Height);
            if (on)
                _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
            _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
            _font.DrawLeft(_sprites, text, new Vector2(box.Right + 8, box.Y + 3), size,
                _settings.LeftColumnTextColor, area.Width - box.Width - 8);
            if (on)
                DrawGlow(box);
        }

        void DrawField(Rectangle area, string label, string value, string field)
        {
            bool focused = _focus == field;
            _font.DrawLeft(_sprites, label, new Vector2(area.X, area.Y - 20), size,
                _settings.LeftColumnTextColor, area.Width);
            _rounded.Fill(_sprites, area, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
            _rounded.Outline(_sprites, area, 0, 1, _settings.ButtonBorderColor);
            _font.DrawLeft(_sprites, focused ? _buffer + "_" : value, new Vector2(area.X + 6, area.Y + 5), size,
                _settings.TextColor, area.Width - 12);
            if (focused)
                DrawGlow(area);
        }
    }

    /// <summary>Draws the box that inserts a floor over everything.</summary>
    /// <param name="question">What it shows as chosen.</param>
    private void DrawInsert(InsertQuestion question)
    {
        InsertPopupLayout layout = InsertLayout;
        MapEditorPromptText words = _settings.Text.Prompt;
        _rounded.Fill(_sprites, layout.Panel, 8, _settings.PanelColor);
        _rounded.Outline(_sprites, layout.Panel, 8, 2, _settings.ButtonBorderColor);
        float size = layout.Above.Height * 0.62f;
        _font.DrawMiddle(_sprites, words.Insert, layout.Title.Center.ToVector2(), layout.Title.Height * 0.6f, _settings.TextColor, layout.Title.Width);
        string floor = FloorTitle(question.Floor);
        DrawChoiceOfPlace(layout.Above, words.Above.Replace("{0}", floor), question.IsAbove, size);
        DrawChoiceOfPlace(layout.Below, words.Below.Replace("{0}", floor), !question.IsAbove, size);
        _font.DrawMiddle(_sprites, words.Size, layout.SizeTitle.Center.ToVector2(), size, _settings.TextColor, layout.SizeTitle.Width);

        _font.DrawMiddle(_sprites, question.Width.ToString(), layout.WidthValue.Center.ToVector2(), layout.WidthValue.Height * 0.7f,
            _settings.TextColor, layout.WidthValue.Width);
        _font.DrawMiddle(_sprites, words.Times, layout.Times.Center.ToVector2(), size, _settings.TextColor, layout.Times.Width);
        _font.DrawMiddle(_sprites, question.Height.ToString(), layout.HeightValue.Center.ToVector2(), layout.HeightValue.Height * 0.7f,
            _settings.TextColor, layout.HeightValue.Width);
        DrawSpinner(layout.WidthUp, true);
        DrawSpinner(layout.WidthDown, false);
        DrawSpinner(layout.HeightUp, true);
        DrawSpinner(layout.HeightDown, false);

        _art.Rect(_sprites, layout.Line, _settings.ButtonBorderColor);
        DrawButton(layout.Add, words.AddFloor);
        DrawButton(layout.Cancel, words.Cancel);
    }

    /// <summary>Draws a tick box of the insert box with its words.</summary>
    /// <param name="row">The line, with the box at its left.</param>
    /// <param name="words">The words.</param>
    /// <param name="ticked">Whether the box is ticked.</param>
    /// <param name="size">The words' size.</param>
    private void DrawChoiceOfPlace(Rectangle row, string words, bool ticked, float size)
    {
        var box = new Rectangle(row.X, row.Y + row.Height / 6, row.Height * 2 / 3, row.Height * 2 / 3);
        _rounded.Fill(_sprites, box, 0, ticked ? _settings.CheckColor : _settings.TextBoxColor);
        _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
        _font.DrawLeft(_sprites, words, new Vector2(box.Right + 10, row.Center.Y - size * _font.LineHeightFraction / 2), size,
            _settings.TextColor, row.Right - box.Right - 10);
    }

    /// <summary>Draws a triangle button of the insert box.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="up">Whether it points up.</param>
    private void DrawSpinner(Rectangle button, bool up)
    {
        _rounded.Fill(_sprites, button, 4, button.Contains(_pointer) ? _settings.HoverColor : _settings.ButtonColor);
        float tip = up ? button.Y + button.Height * 0.25f : button.Bottom - button.Height * 0.25f;
        float foot = up ? button.Bottom - button.Height * 0.25f : button.Y + button.Height * 0.25f;
        float half = button.Height * 0.32f;
        _art.Triangle(_sprites, new Vector2(button.Center.X, tip), new Vector2(button.Center.X - half, foot),
            new Vector2(button.Center.X + half, foot), _settings.TextColor);
    }

    /// <summary>Draws the question over everything: its words, and a button for each answer.</summary>
    private void DrawPrompt()
    {
        if (_prompt is null)
            return;

        (Rectangle panel, Rectangle message, Rectangle[] buttons) = PromptLayout;
        _rounded.Fill(_sprites, panel, 8, _settings.PanelColor);
        _rounded.Outline(_sprites, panel, 8, 2, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, _prompt.Message, message.Center.ToVector2(), message.Height * 0.4f, _settings.TextColor, message.Width);
        for (int i = 0; i < buttons.Length; i++)
            DrawButton(buttons[i], _prompt.Buttons[i].Label);
    }
}
