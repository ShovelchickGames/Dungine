// 261211_code
// 261211_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>A question being asked: its words and what each answer does.</summary>
/// <param name="Message">The question.</param>
/// <param name="Buttons">The answers, each with the words on its button.</param>
internal sealed record Prompt(string Message, (string Label, Action Answer)[] Buttons);

/// <summary>The box that inserts a floor, as it is filled in.</summary>
/// <param name="Floor">The floor the new one goes above or below.</param>
/// <param name="IsAbove">Whether it goes above.</param>
/// <param name="Width">The new floor's number of cells across.</param>
/// <param name="Height">Its number of cells down.</param>
internal sealed record InsertQuestion(FloorEntry Floor, bool IsAbove, int Width, int Height);

/// <summary>Where the parts of the box that inserts a floor are.</summary>
/// <param name="Panel">The box.</param>
/// <param name="Title">Its title.</param>
/// <param name="Above">The line with the "above" tick box.</param>
/// <param name="Below">The line with the "below" tick box.</param>
/// <param name="SizeTitle">The size's heading.</param>
/// <param name="WidthUp">The triangle that widens the floor.</param>
/// <param name="WidthValue">The width.</param>
/// <param name="WidthDown">The triangle that narrows it.</param>
/// <param name="Times">The sign between the width and the height.</param>
/// <param name="HeightUp">The triangle that heightens the floor.</param>
/// <param name="HeightValue">The height.</param>
/// <param name="HeightDown">The triangle that shortens it.</param>
/// <param name="Line">The line above the buttons.</param>
/// <param name="Add">The button that inserts the floor.</param>
/// <param name="Cancel">The button that closes the box.</param>
internal sealed record InsertPopupLayout(
    Rectangle Panel, Rectangle Title, Rectangle Above, Rectangle Below, Rectangle SizeTitle, Rectangle WidthUp, Rectangle WidthValue,
    Rectangle WidthDown, Rectangle Times, Rectangle HeightUp, Rectangle HeightValue, Rectangle HeightDown, Rectangle Line,
    Rectangle Add, Rectangle Cancel);

/// <summary>A door icon and its own north, east, south, and west controls.</summary>
internal sealed record DoorStyleOptions(DungeonDoorStyle Style, Rectangle Area, Rectangle[] Boxes);

/// <summary>The door styles and the controls for the active door face.</summary>
internal sealed record DoorOptionsLayout(Rectangle Area, DoorStyleOptions[] Styles, Rectangle LeftTorch,
    Rectangle RightTorch, Rectangle Inward, Rectangle Outward, Rectangle Writing, Rectangle Ink);

/// <summary>The picture beside an option's tick boxes: a swatch of a tile or an edge.</summary>
/// <param name="Key">Its name in <c>tooltips</c> in the editor's settings, where its tooltip is.</param>
/// <param name="Tile">The tile it shows, or <see cref="EditorTile.Empty"/> if it shows an edge.</param>
/// <param name="Edge">The edge it shows, if it shows one.</param>
/// <param name="Hidden">Whether the edge is a hidden door.</param>
internal sealed record PanelIcon(string Key, EditorTile Tile, DungeonEdge Edge = DungeonEdge.Open, bool Hidden = false);

/// <summary>Formats the coordinates shown when the pointer is over a map square.</summary>
internal static class MapEditorInfo
{
    /// <summary>Returns grid coordinates for an empty editor, or floor coordinates for a square on the loaded floor.</summary>
    /// <param name="editor">The floor shown, or <see langword="null"/> for none.</param>
    /// <param name="cells">The cells across and down the grid.</param>
    /// <param name="column">The square's column on the grid.</param>
    /// <param name="row">The square's row on the grid.</param>
    /// <returns>The words, or <see langword="null"/> if the square is off the floor.</returns>
    internal static string? Coordinates(FloorEditor? editor, int cells, int column, int row)
    {
        if (editor is null)
            return $"{column}, {row}";

        (int x, int y) = MapEditorLayout.FloorCell(cells, editor.Width, editor.Height, column, row);
        return editor.InFloor(x, y) ? $"{x}, {y}" : null;
    }
}

/// <summary>What a widget in the options for a cell is.</summary>
internal enum PanelWidgetKind
{
    /// <summary>A swatch of what the options after it set; when it has an option of its own, clicking it turns the option on or off.</summary>
    Icon,
    /// <summary>A tick box with its words.</summary>
    Check,
    /// <summary>A box to type in.</summary>
    Text,
    /// <summary>A box that opens a list to pick one from.</summary>
    Choice,
}

/// <summary>One widget in the options for a cell.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Option">The option it belongs to; see <see cref="FloorOptions"/>. Empty for an icon that is not itself an option.</param>
/// <param name="Label">Its words; empty when the icon says it.</param>
/// <param name="Area">Where it is, in the window.</param>
/// <param name="Icon">The swatch an icon widget shows; null for the others.</param>
internal sealed record PanelWidget(PanelWidgetKind Kind, string Option, string Label, Rectangle Area, PanelIcon? Icon = null)
{
    /// <summary>For the icon in the middle of a compass, the kind its tick boxes set; empty for every other widget.</summary>
    public string Compass { get; init; } = "";
}

/// <summary>Layout arithmetic for the Dungeon Crawler Map Editor that needs nothing but numbers.</summary>
internal static class MapEditorLayout
{
    /// <summary>The square grid: as tall as the window less a <see cref="GridMargin"/> border, centred across it (or as wide as a window that is narrower than tall).</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="numberMargin">The width of the strip kept free on each side for the column and row numbers; the columns beside the grid end at its outer edge.</param>
    /// <returns>The grid's area in the window.</returns>
    public static Rectangle Grid(int width, int height, int numberMargin = 0)
    {
        int side = Math.Max(1, Math.Min(width, height) - 2 * (GridMargin + numberMargin));
        return new Rectangle((width - side) / 2, (height - side) / 2, side, side);
    }

    /// <summary>The space left of the grid, with a small gap from the window's edge and the grid, where the buttons and floor list go.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area, as tall as the window.</returns>
    public static Rectangle LeftColumn(int width, int height)
    {
        int gap = Math.Max(4, height / 60);
        return new Rectangle(gap, 0, Math.Max(1, Grid(width, height).X - 2 * gap), height);
    }

    /// <summary>The mini-map: a square at the top of the space left of the grid, as wide as the floor bar's "+", box and "-".</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The mini-map's area.</returns>
    public static Rectangle MiniMap(int width, int height, float rowFraction)
    {
        int side = 2 * RowHeight(height, rowFraction) + FloorBoxWidth(width, height, rowFraction) + 2 * BarGap;
        return new Rectangle(LeftColumn(width, height).X, (int)(height * 0.02f), side, side);
    }

    /// <summary>The space in pixels between the floor bar's controls.</summary>
    private const int BarGap = 3;

    /// <summary>Gives the width of the floor box and of Save, which share equally what the square "+" and "-" leave of the column.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The width, in pixels.</returns>
    private static int FloorBoxWidth(int width, int height, float rowFraction) =>
        Math.Max(1, (LeftColumn(width, height).Width - 2 * RowHeight(height, rowFraction) - 3 * BarGap) / 2);

    /// <summary>The Close button: at the bottom of the space left of the grid, at its right, the size of the Save button.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The button's area.</returns>
    public static Rectangle CloseButton(int width, int height, float rowFraction)
    {
        Rectangle save = FloorBar(width, height, rowFraction).Save;
        return new Rectangle(save.X, ButtonsTop(height, rowFraction), save.Width, save.Height);
    }

    /// <summary>The top of the Close button.</summary>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The button's top.</returns>
    public static int ButtonsTop(int height, float rowFraction) => height - (int)(height * 0.02f) - RowHeight(height, rowFraction);

    /// <summary>Gives the height of a control.</summary>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The height, at least 1 pixel.</returns>
    private static int RowHeight(int height, float rowFraction) => Math.Max(1, (int)(height * rowFraction));

    /// <summary>The off-white border round the grid, in pixels.</summary>
    public const int GridMargin = 6;

    /// <summary>
    /// The floor bar under the mini-map: a "+" button, the box that opens the list of floors, a "-" button and the Save button.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">The bar's height as a part of the window's height.</param>
    /// <returns>The four areas, the box and Save sharing equally what the square buttons leave.</returns>
    public static (Rectangle Plus, Rectangle Box, Rectangle Minus, Rectangle Save) FloorBar(int width, int height, float rowFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = MiniMap(width, height, rowFraction).Bottom + 2 * BarGap;
        int wide = FloorBoxWidth(width, height, rowFraction);
        var plus = new Rectangle(column.X, top, rowHeight, rowHeight);
        var box = new Rectangle(plus.Right + BarGap, top, wide, rowHeight);
        var minus = new Rectangle(box.Right + BarGap, top, rowHeight, rowHeight);
        return (plus, box, minus, new Rectangle(column.Right - wide, top, wide, rowHeight));
    }

    /// <summary>
    /// The list of floors under the floor bar, one floor to a line, down to above the Close button. When the floors do not all
    /// fit, it scrolls a floor at a time and has a scroll bar at its right.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="floors">The number of floors.</param>
    /// <param name="firstLine">The floor asked to be at the top; kept within what the list can scroll to.</param>
    /// <param name="rowFraction">A line's height as a part of the window's height.</param>
    /// <param name="scrollBarFraction">The scroll bar's width as a part of the window's height.</param>
    /// <returns>The places of the floors in view, and the scroll bar.</returns>
    public static FloorListLayout FloorList(int width, int height, int floors, int firstLine, float rowFraction, float scrollBarFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = FloorBar(width, height, rowFraction).Box.Bottom + 2;
        int bottom = ButtonsTop(height, rowFraction) - (int)(height * 0.08f);
        int linesThatFit = Math.Max(0, Math.Min(floors, (bottom - top) / rowHeight));
        int lastFirstLine = linesThatFit == 0 ? 0 : Math.Max(0, floors - linesThatFit);
        int first = Math.Clamp(firstLine, 0, lastFirstLine);
        var area = new Rectangle(column.X, top, column.Width, linesThatFit * rowHeight);

        int barWidth = lastFirstLine > 0 ? Math.Max(4, (int)(height * scrollBarFraction)) : 0;
        Rectangle track = Rectangle.Empty;
        Rectangle thumb = Rectangle.Empty;
        if (barWidth > 0)
        {
            track = new Rectangle(area.Right - barWidth, top, barWidth, area.Height);
            int thumbHeight = Math.Max(barWidth, track.Height * linesThatFit / floors);
            thumb = new Rectangle(track.X, track.Y + (track.Height - thumbHeight) * first / lastFirstLine, barWidth, thumbHeight);
        }

        int rowWidth = Math.Max(1, area.Width - barWidth);
        Rectangle[] rows = [.. Enumerable.Range(0, linesThatFit).Select(i => new Rectangle(area.X, top + i * rowHeight, rowWidth, rowHeight))];
        return new FloorListLayout(area, rows, first, lastFirstLine, linesThatFit, track, thumb);
    }

    /// <summary>The question box: a panel in the middle of the window with the question above a row of answer buttons.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="widthFraction">The panel's width as a part of the window's width.</param>
    /// <param name="buttons">The number of answers.</param>
    /// <returns>The panel, the area for the question and the area of each answer.</returns>
    public static (Rectangle Panel, Rectangle Message, Rectangle[] Buttons) Prompt(int width, int height, float widthFraction, int buttons)
    {
        int panelWidth = Math.Max(1, (int)(width * widthFraction));
        int panelHeight = Math.Max(1, (int)(height * 0.24f));
        var panel = new Rectangle((width - panelWidth) / 2, (height - panelHeight) / 2, panelWidth, panelHeight);
        int pad = Math.Max(4, height / 60);
        int buttonHeight = (int)(panelHeight * 0.3f);
        var message = new Rectangle(panel.X + pad, panel.Y + pad, Math.Max(1, panel.Width - 2 * pad), Math.Max(1, panelHeight - buttonHeight - 3 * pad));
        int count = Math.Max(1, buttons);
        int buttonWidth = Math.Max(1, (panel.Width - pad * (count + 1)) / count);
        Rectangle[] answers = [.. Enumerable.Range(0, buttons).Select(i =>
            new Rectangle(panel.X + pad + i * (buttonWidth + pad), panel.Bottom - pad - buttonHeight, buttonWidth, buttonHeight))];
        return (panel, message, answers);
    }

    /// <summary>
    /// The strip of floor tabs under the floor bar: a numbered tab for each floor in a line. When they do not all fit, the strip
    /// shows the ones round the floor on the grid, with a step button at each end for the floor before and after it.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <param name="floors">The number of floors.</param>
    /// <param name="loaded">The place in the list of the floor on the grid.</param>
    /// <returns>The places of the tabs in view and of the step buttons.</returns>
    public static FloorTabsLayout FloorTabs(int width, int height, float rowFraction, int floors, int loaded)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = FloorBar(width, height, rowFraction).Plus.Bottom + BarGap;
        int tabWidth = rowHeight * 5 / 4;
        int pitch = tabWidth + BarGap;
        bool all = floors * pitch - BarGap <= column.Width;
        int room = all ? column.Width : column.Width - 2 * (rowHeight + BarGap);
        int fit = Math.Max(1, Math.Min(floors, (room + BarGap) / pitch));
        int first = all ? 0 : Math.Clamp(loaded - fit / 2, 0, floors - fit);
        int left = column.X + (all ? 0 : rowHeight + BarGap);
        Rectangle[] tabs = [.. Enumerable.Range(0, fit).Select(i => new Rectangle(left + i * pitch, top, tabWidth, rowHeight))];
        Rectangle before = all ? Rectangle.Empty : new Rectangle(column.X, top, rowHeight, rowHeight);
        Rectangle after = all ? Rectangle.Empty : new Rectangle(column.Right - rowHeight, top, rowHeight, rowHeight);
        return new FloorTabsLayout(tabs, first, before, after);
    }

    /// <summary>The space for the options: the left column between the floor bar and the Close button.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The area.</returns>
    public static Rectangle OptionsArea(int width, int height, float rowFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int top = FloorBar(width, height, rowFraction).Plus.Bottom + 2 * BarGap + RowHeight(height, rowFraction) + 8;
        return new Rectangle(column.X, top, column.Width, Math.Max(1, ButtonsTop(height, rowFraction) - 4 - top));
    }

    /// <summary>Lays out the existing options for the selected component in the right column.</summary>
    /// <param name="component">The component.</param>
    /// <param name="body">The space below the right column's heading.</param>
    /// <param name="rowHeight">The height of a line.</param>
    /// <param name="sides">The names of the sides, in the order north, east, south, west.</param>
    /// <returns>The widgets.</returns>
    internal static List<PanelWidget> ComponentOptions(PanelWidget component, Rectangle body, int rowHeight, string[] sides)
    {
        if (component.Compass == FloorOptions.VisibleDoor)
            return []; // The visible door has a dedicated panel for its sides and styles.
        if (component.Compass.Length > 0)
            return [.. Enum.GetValues<Facing>().Select(side => new PanelWidget(PanelWidgetKind.Check,
                FloorOptions.ForSide(component.Compass, side), sides[(int)side],
                new Rectangle(body.X, body.Y + (int)side * (rowHeight + 5), body.Width, rowHeight)))];

        int swatch = Math.Min(body.Width, rowHeight);
        var placement = component with { Area = new Rectangle(body.X, body.Y, swatch, swatch) };
        var options = new List<PanelWidget> { placement };
        if (component.Option == FloorOptions.Combat || FloorOptions.WithText.Contains(component.Option))
        {
            PanelWidgetKind kind = component.Option == FloorOptions.Combat ? PanelWidgetKind.Choice : PanelWidgetKind.Text;
            options.Add(new PanelWidget(kind, component.Option, "", new Rectangle(body.X, body.Y + rowHeight + 8, body.Width, rowHeight)));
        }
        return options;
    }

    /// <summary>
    /// The box that inserts a floor, in the middle of the window: the title, the two places, the size's heading, a triangle
    /// above and below each of the width and height, a line, and two buttons.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>Where each part is.</returns>
    public static InsertPopupLayout InsertPopup(int width, int height)
    {
        int unit = Math.Max(4, height / 23);
        var panel = new Rectangle((width - 11 * unit) / 2, (height - 12 * unit) / 2, 11 * unit, 12 * unit);
        Rectangle At(float x, float y, float wide, float high) => new(
            panel.X + (int)(x * unit), panel.Y + (int)(y * unit), (int)(wide * unit), (int)(high * unit));

        return new InsertPopupLayout(panel,
            Title: At(0.5f, 0.4f, 10, 1.2f),
            Above: At(2, 2, 8, 0.9f),
            Below: At(2, 3.1f, 8, 0.9f),
            SizeTitle: At(0.5f, 4.4f, 10, 0.9f),
            WidthUp: At(2, 5.5f, 2.5f, 0.9f),
            WidthValue: At(2, 6.5f, 2.5f, 1.2f),
            WidthDown: At(2, 7.8f, 2.5f, 0.9f),
            Times: At(4.75f, 6.5f, 1.5f, 1.2f),
            HeightUp: At(6.5f, 5.5f, 2.5f, 0.9f),
            HeightValue: At(6.5f, 6.5f, 2.5f, 1.2f),
            HeightDown: At(6.5f, 7.8f, 2.5f, 0.9f),
            Line: At(0.8f, 9.3f, 9.4f, 0) with { Height = 2 },
            Add: At(0.8f, 10, 4.5f, 1.3f),
            Cancel: At(5.7f, 10, 4.5f, 1.3f));
    }

    /// <summary>The right column: its heading, the line under it and the space below.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="left">Where the right column starts.</param>
    /// <param name="titleFraction">The height of the heading as a part of the window's height.</param>
    /// <returns>Where each part is.</returns>
    public static (Rectangle Title, Rectangle Rule, Rectangle Body) RightColumn(int width, int height, int left, float titleFraction)
    {
        int gap = Math.Max(4, height / 60);
        int x = left + gap, wide = Math.Max(1, width - x - gap);
        var title = new Rectangle(x, (int)(height * 0.02f), wide, (int)(height * titleFraction));
        var rule = new Rectangle(x, title.Bottom + gap / 3, wide, 2);
        int top = rule.Bottom + gap;
        return (title, rule, new Rectangle(x, top, wide, Math.Max(1, height - top - gap)));
    }

    /// <summary>The entrance's four tick boxes, one under another.</summary>
    /// <param name="body">The space under the right column's heading.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <returns>The boxes, in the order of <see cref="EntranceSetting"/>.</returns>
    public static Rectangle[] EntranceBoxes(Rectangle body, int boxSide) =>
        [.. Enum.GetValues<EntranceSetting>().Select((_, i) => new Rectangle(body.X, body.Y + i * (boxSide * 3 / 2), boxSide, boxSide))];

    /// <summary>Where a click ticks an entrance box: the box and its words, to the column's edge.</summary>
    /// <param name="box">The tick box.</param>
    /// <param name="right">The right edge of the column.</param>
    /// <returns>The area.</returns>
    public static Rectangle EntranceRow(Rectangle box, int right) => new(box.X, box.Y - box.Height / 4, right - box.X, box.Height * 3 / 2);

    /// <summary>Lays out a compass for each style and the active door face's detail fields.</summary>
    /// <param name="body">The space below the right column's heading.</param>
    /// <param name="iconSide">The side of a door's icon.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <param name="boxGap">The space between tick boxes.</param>
    /// <returns>The layout.</returns>
    public static DoorOptionsLayout DoorOptions(Rectangle body, int iconSide, int boxSide, int boxGap)
    {
        int gap = Math.Max(6, boxGap);
        boxSide = Math.Min(boxSide, Math.Max(1, (body.Width - 5 * gap) / 5));
        int step = boxSide + gap;
        int rowHeight = 3 * boxSide + 2 * gap;
        int icon = Math.Clamp(iconSide, boxSide, Math.Max(boxSide, Math.Min(rowHeight, body.Width - 3 * step)));
        DungeonDoorStyle[] styles = [.. Enum.GetValues<DungeonDoorStyle>().Where(style => style != DungeonDoorStyle.Arched)];
        var rows = new DoorStyleOptions[styles.Length];
        for (int index = 0; index < styles.Length; index++)
        {
            int y = body.Y + index * (rowHeight + gap);
            int start = body.X + icon + gap;
            Rectangle Box(int x, int r) => new(start + x * step, y + r * step, boxSide, boxSide);
            rows[index] = new DoorStyleOptions(styles[index],
                new Rectangle(body.X, y + (rowHeight - icon) / 2, icon, icon),
                [Box(1, 0), Box(2, 1), Box(1, 2), Box(0, 1)]);
        }
        int details = body.Y + styles.Length * (rowHeight + gap) + 28;
        var leftTorch = new Rectangle(body.X, details, body.Width, 22);
        var rightTorch = new Rectangle(body.X, leftTorch.Bottom + gap, body.Width, 22);
        var inward = new Rectangle(body.X, rightTorch.Bottom + gap, body.Width, 22);
        var outward = new Rectangle(body.X, inward.Bottom + gap, body.Width, 22);
        var writing = new Rectangle(body.X, outward.Bottom + 26, body.Width, 25);
        var ink = new Rectangle(body.X, writing.Bottom + 26, body.Width, 25);
        return new DoorOptionsLayout(new Rectangle(body.X, body.Y, body.Width, ink.Bottom - body.Y), rows, leftTorch, rightTorch, inward, outward, writing, ink);
    }

    /// <summary>The space in pixels above and below an icon in a line, and between the widgets of a line and between compass blocks.</summary>
    private const int Pad = 3, Between = 6;

    /// <summary>
    /// Lays out the options for a cell. Every icon is <paramref name="iconSide"/> pixels square (the size of a grid cell). The four kinds
    /// of door and the light source are a compass: the icon in the middle, with the tick boxes of north above it, south below it, west
    /// left of it and east right of it, each <paramref name="boxGap"/> pixels from the icon and centred on it, and
    /// <paramref name="compassPerRow"/> of them side by side. The stairs up stand right of the hidden two-way door and the stairs
    /// down right of the hidden one-way door, level with its icon. The other lines are one icon, or several, then any tick box, text
    /// box or list, which takes the width that is left. The stairs, entrance, exit, darkness, magic seal, inaccessible, pit, chute, rotators, key, chest,
    /// combat and teleporter have no tick box: their icon is clicked. An icon's area and a tick box's area are exactly what is drawn.
    /// In an area too short for them, the lines are packed with no space between them.
    /// </summary>
    /// <param name="area">The area for the options.</param>
    /// <param name="compassPerRow">How many compass blocks stand side by side.</param>
    /// <param name="iconSide">The side of an icon.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <param name="boxGap">The distance from a compass icon to its tick boxes.</param>
    /// <param name="visibleDoorSide">The side of the visible two-way door's icon, which has no tick boxes.</param>
    /// <param name="pad">The space in pixels above and below an icon in a line.</param>
    /// <returns>The widgets, and the height of a plain line.</returns>
    public static (List<PanelWidget> Widgets, int RowHeight) PanelWidgets(Rectangle area, int compassPerRow, int iconSide, int boxSide, int boxGap,
        int visibleDoorSide, int pad = Pad)
    {
        var widgets = new List<PanelWidget>();
        int rowHeight = iconSide + 2 * pad;
        int y = area.Y;

        void Row(params (PanelWidgetKind Kind, string Option, float Weight, PanelIcon? Icon)[] parts)
        {
            int fixedWidth = parts.Sum(part => part.Kind switch { PanelWidgetKind.Icon => iconSide, PanelWidgetKind.Check => boxSide, _ => 0 }) + (parts.Length - 1) * Between;
            float flexible = parts.Where(part => part.Kind is PanelWidgetKind.Text or PanelWidgetKind.Choice).Sum(part => part.Weight);
            float spare = Math.Max(1, area.Width - fixedWidth);
            int x = area.X;
            foreach ((PanelWidgetKind kind, string option, float weight, PanelIcon? icon) in parts)
            {
                switch (kind)
                {
                    case PanelWidgetKind.Icon:
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y + pad, iconSide, iconSide), icon));
                        x += iconSide + Between;
                        break;
                    case PanelWidgetKind.Check:
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y + (rowHeight - boxSide) / 2, boxSide, boxSide)));
                        x += boxSide + Between;
                        break;
                    default:
                        int width = (int)(spare * weight / flexible);
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y, width, rowHeight)));
                        x += width + Between;
                        break;
                }
            }

            y += rowHeight;
        }

        (PanelWidgetKind, string, float, PanelIcon?) Icon(PanelIcon icon, string option = "") => (PanelWidgetKind.Icon, option, 0, icon);
        (PanelWidgetKind, string, float, PanelIcon?) Check(string option) => (PanelWidgetKind.Check, option, 0, null);
        (PanelWidgetKind, string, float, PanelIcon?) Box(PanelWidgetKind kind, string option, float weight = 1) => (kind, option, weight, null);

        var pending = new List<(PanelIcon Icon, string Kind, PanelIcon? Extra, string ExtraOption)>();

        // Compass blocks wait until a row of them is full, then are laid out side by side and centred.
        void Sides(PanelIcon icon, string kind, PanelIcon? extra = null, string extraOption = "")
        {
            pending.Add((icon, kind, extra, extraOption));
            if (pending.Count == compassPerRow)
                FlushCompass();
        }

        void FlushCompass()
        {
            if (pending.Count == 0)
                return;

            int blockSide = iconSide + 2 * (boxGap + boxSide);
            int total = pending.Sum(block => blockSide + (block.Extra is null ? 0 : Between + iconSide)) + (pending.Count - 1) * Between;
            int x = area.X + Math.Max(0, (area.Width - total) / 2);
            foreach ((PanelIcon icon, string kind, PanelIcon? extra, string extraOption) in pending)
            {
                int iconX = x + boxSide + boxGap, iconY = y + boxSide + boxGap;
                int boxX = iconX + (iconSide - boxSide) / 2, boxY = iconY + (iconSide - boxSide) / 2;
                Rectangle Box(int left, int top) => new(left, top, boxSide, boxSide);
                if (kind == FloorOptions.VisibleDoor)
                {
                    // Its sides are ticked in the right column, so it is a bigger icon in the block's place.
                    var door = new Rectangle(x + (blockSide - visibleDoorSide) / 2, y + (blockSide - visibleDoorSide) / 2, visibleDoorSide, visibleDoorSide);
                    widgets.Add(new PanelWidget(PanelWidgetKind.Icon, "", "", door, icon) { Compass = kind });
                    x += blockSide + Between;
                    continue;
                }

                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.North), "", Box(boxX, y)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.West), "", Box(x, boxY)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Icon, "", "", new Rectangle(iconX, iconY, iconSide, iconSide), icon) { Compass = kind });
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.East), "", Box(iconX + iconSide + boxGap, boxY)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.South), "", Box(boxX, iconY + iconSide + boxGap)));
                x += blockSide;
                if (extra is not null)
                {
                    widgets.Add(new PanelWidget(PanelWidgetKind.Icon, extraOption, "", new Rectangle(x + Between, iconY, iconSide, iconSide), extra));
                    x += Between + iconSide;
                }

                x += Between;
            }

            pending.Clear();
            y += blockSide + pad;
        }

        PanelIcon Tile(string key, EditorTile tile) => new(key, tile);

        Sides(new PanelIcon("visibleDoor", EditorTile.Empty, DungeonEdge.Door), FloorOptions.VisibleDoor);
        Sides(new PanelIcon("hiddenDoor", EditorTile.Empty, DungeonEdge.Door, true), FloorOptions.HiddenDoor,
            new PanelIcon("stairsUp", EditorTile.StairsUp), FloorOptions.StairsUp);
        Sides(new PanelIcon("visibleOneWay", EditorTile.Empty, DungeonEdge.OneWayNorth), FloorOptions.VisibleOneWay);
        Sides(new PanelIcon("hiddenOneWay", EditorTile.Empty, DungeonEdge.OneWayNorth, true), FloorOptions.HiddenOneWay,
            new PanelIcon("stairsDown", EditorTile.StairsDown), FloorOptions.StairsDown);
        FlushCompass();
        Sides(Tile("lightSource", EditorTile.LightSource), FloorOptions.LightSource);
        FlushCompass();
        Row(Icon(Tile("entrance", EditorTile.Entrance), FloorOptions.Entrance), Icon(Tile("exit", EditorTile.Exit), FloorOptions.Exit));
        Row(Icon(Tile("darkness", EditorTile.Darkness), FloorOptions.Darkness));
        Row(Icon(Tile("magicSeal", EditorTile.MagicSeal), FloorOptions.MagicSeal));
        Row(Icon(Tile("inaccessible", EditorTile.Inaccessible), FloorOptions.Inaccessible));
        Row(Icon(Tile("pit", EditorTile.Pit), FloorOptions.Pit), Icon(Tile("chute", EditorTile.Chute), FloorOptions.Chute),
            Icon(Tile("rotatorClockwise", EditorTile.RotatorClockwise), FloorOptions.RotatorClockwise),
            Icon(Tile("rotatorCounterClockwise", EditorTile.RotatorCounterClockwise), FloorOptions.RotatorCounterClockwise));
        Row(Icon(Tile("messageSign", EditorTile.Message), FloorOptions.Message), Icon(Tile("messagePost", EditorTile.MessagePost), FloorOptions.Message), Check(FloorOptions.Message), Box(PanelWidgetKind.Text, FloorOptions.Message));
        Row(Icon(Tile("comment", EditorTile.Comment), FloorOptions.Comment), Check(FloorOptions.Comment), Box(PanelWidgetKind.Text, FloorOptions.Comment));
        Row(Icon(Tile("key", EditorTile.Key), FloorOptions.Key), Icon(Tile("chest", EditorTile.Chest), FloorOptions.Chest));
        Row(Icon(Tile("combat", EditorTile.Combat), FloorOptions.Combat), Box(PanelWidgetKind.Choice, FloorOptions.Combat));
        Row(Icon(Tile("specialEvent", EditorTile.SpecialEvent), FloorOptions.SpecialEvent), Check(FloorOptions.SpecialEvent));
        Row(Icon(Tile("teleporter", EditorTile.Teleporter), FloorOptions.Teleporter));
        return pad > 0 && widgets.Max(widget => widget.Area.Bottom) > area.Bottom
            ? PanelWidgets(area, compassPerRow, iconSide, boxSide, boxGap, visibleDoorSide, 0)
            : (widgets, rowHeight);
    }

    /// <summary>The area of a grid cell. Cell edges are rounded from the grid's own size, so the cells fill it exactly.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="column">The column, from 0 at the left.</param>
    /// <param name="row">The row, from 0 at the top.</param>
    /// <returns>The cell's area.</returns>
    public static Rectangle Cell(Rectangle grid, int cells, int column, int row)
    {
        int left = grid.X + Edge(column, grid.Width, cells);
        int right = grid.X + Edge(column + 1, grid.Width, cells);
        int top = grid.Y + Edge(row, grid.Height, cells);
        int bottom = grid.Y + Edge(row + 1, grid.Height, cells);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    /// <summary>Finds where the line before a cell lies, in pixels from the grid's edge. <see cref="Cell"/> and <see cref="CellAt"/> both go by this, so a click lands in the cell it is drawn in.</summary>
    /// <param name="index">The line's place, from 0 at the grid's edge.</param>
    /// <param name="length">The grid's length along the axis, in pixels.</param>
    /// <param name="cells">The cells along the axis.</param>
    /// <returns>The place, in pixels.</returns>
    private static int Edge(int index, int length, int cells) => (int)MathF.Round(index * (float)length / cells);

    /// <summary>Finds the cell along one axis that holds an offset in pixels from the grid's edge, against the same edges the cells are drawn from.</summary>
    /// <param name="offset">The offset, in pixels.</param>
    /// <param name="length">The grid's length along the axis, in pixels.</param>
    /// <param name="cells">The cells along the axis.</param>
    /// <returns>The cell, which may be off the grid.</returns>
    internal static int CellAlong(int offset, int length, int cells)
    {
        int index = Math.Clamp(offset * cells / length, 0, cells - 1);
        while (index > 0 && offset < Edge(index, length, cells))
            index--;

        while (index < cells - 1 && offset >= Edge(index + 1, length, cells))
            index++;

        return index;
    }

    /// <summary>Finds the grid cell under a point: the cell that <see cref="Cell"/> draws there, to the pixel.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>The cell's column and row, or <see langword="null"/> if the point is outside the grid.</returns>
    public static (int Column, int Row)? CellAt(Rectangle grid, int cells, Point point) =>
        grid.Contains(point) ? (CellAlong(point.X - grid.X, grid.Width, cells), CellAlong(point.Y - grid.Y, grid.Height, cells)) : null;

    /// <summary>Finds the grid cell for a floor's cell, with the floor in the middle of the grid (a floor of an odd size is half a cell nearer the top left).</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="x">The floor cell's column, from 0 at the left.</param>
    /// <param name="y">The floor cell's row, from 0 at the top.</param>
    /// <returns>The grid column and row (negative or past the grid if the floor is bigger than the grid).</returns>
    public static (int Column, int Row) GridCell(int cells, int floorWidth, int floorHeight, int x, int y) =>
        (x + (cells - floorWidth) / 2, y + (cells - floorHeight) / 2);

    /// <summary>Finds the floor's cell under a grid cell, the other way round from <see cref="GridCell"/>.</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row from the top.</param>
    /// <returns>The floor cell's column and row; they are outside the floor if the grid cell is.</returns>
    public static (int X, int Y) FloorCell(int cells, int floorWidth, int floorHeight, int column, int row) =>
        (column - (cells - floorWidth) / 2, row - (cells - floorHeight) / 2);
}

/// <summary>Where the floor tabs and their step buttons are.</summary>
/// <param name="Tabs">A place for each tab in view; the first is for floor <see cref="First"/> of the list.</param>
/// <param name="First">The place in the list of the first floor in view.</param>
/// <param name="Previous">The button for the floor before the one on the grid, or an empty area when every floor has a tab.</param>
/// <param name="Next">The button for the floor after it, or an empty area when every floor has a tab.</param>
internal readonly record struct FloorTabsLayout(Rectangle[] Tabs, int First, Rectangle Previous, Rectangle Next);

/// <summary>Where the list of floors and its scroll bar are.</summary>
/// <param name="Area">The space the list takes, scroll bar included; the mouse wheel scrolls the list when over it.</param>
/// <param name="Rows">A place for each floor in view; the first is for floor <see cref="FirstFloor"/> of the list.</param>
/// <param name="FirstLine">The floor at the top.</param>
/// <param name="LastFirstLine">The furthest floor that can be at the top; 0 when every floor fits.</param>
/// <param name="LinesInView">How many floors fit.</param>
/// <param name="Track">The scroll bar, or an empty area when every floor fits.</param>
/// <param name="Thumb">The part of the scroll bar showing which floors are in view.</param>
internal readonly record struct FloorListLayout(
    Rectangle Area, Rectangle[] Rows, int FirstLine, int LastFirstLine, int LinesInView, Rectangle Track, Rectangle Thumb)
{
    /// <summary>The place in the list of the first floor in view.</summary>
    public int FirstFloor => FirstLine;

    /// <summary>Whether a floor is in view.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns><see langword="true"/> if it has a place on screen.</returns>
    public bool Shows(int floor) => floor >= FirstFloor && floor < FirstFloor + Rows.Length;

    /// <summary>The first floor to have at the top so a floor is in view, moving the list no further than it must.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns>The place of the floor at the top.</returns>
    public int FirstLineShowing(int floor) =>
        Math.Clamp(Math.Max(Math.Min(FirstLine, floor), floor - LinesInView + 1), 0, LastFirstLine);

    /// <summary>The line at the top when the middle of the thumb is at a height on the scroll bar.</summary>
    /// <param name="y">The height in the window.</param>
    /// <returns>The line.</returns>
    public int LineAt(int y)
    {
        int travel = Track.Height - Thumb.Height;
        return travel <= 0 ? 0 : Math.Clamp((int)MathF.Round((y - Track.Y - Thumb.Height / 2f) * LastFirstLine / travel), 0, LastFirstLine);
    }
}
