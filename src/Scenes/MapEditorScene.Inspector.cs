// 261211_code
// 261211_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// The map editor's object inspector: picking, adding and changing the objects of the selected cell, and drawing their
/// rows.
/// </summary>
internal sealed partial class MapEditorScene
{
    /// <summary>A cell or side an object is waiting to be told, once the next click on the grid names it.</summary>
    /// <param name="Item">The object, as it is, or with the values it starts with if new.</param>
    /// <param name="Prop">The property the click gives.</param>
    /// <param name="Kind">Whether it is a cell or a side.</param>
    /// <param name="IsNew">Whether the object is not on the floor yet.</param>
    private sealed record PendingTarget(FloorObject Item, string Prop, FloorPropType Kind, bool IsNew);

    /// <summary>Acts on a click on the inspector's buttons, boxes and fields.</summary>
    /// <returns><see langword="true"/> if the click was on one.</returns>
    private bool ClickInspector()
    {
        if (!Inspecting || _editor is not { } editor || _selected is not { } cell)
            return false;

        List<InspectedObject> objects = CellObjects;
        FloorRegistry registry = _data.FloorRegistry;
        foreach (InspectorRow row in InspectorRows)
        {
            bool hit = row.Kind switch
            {
                InspectorKind.Check => row.Area.Contains(_pointer),
                InspectorKind.ObjectHeader => row.Button.Contains(_pointer),
                InspectorKind.Heading or InspectorKind.Info => false,
                _ => row.Button.Contains(_pointer),
            };
            if (!hit || !row.Enabled)
                continue;

            _focus = null;
            _label = "";
            FloorDocument floor = editor.ToFile();
            FloorObject? item = row.Object >= 0 ? objects[row.Object].Object : null;
            switch (row.Kind)
            {
                case InspectorKind.Add:
                    _adding = InspectorAddState.ChoosingType;
                    break;
                case InspectorKind.TypeChoice when registry.FindObject(row.Type) is { Entry.Placement: FloorPlacement.Side }:
                    _adding = InspectorAddState.ChoosingSide;
                    _addType = row.Type;
                    break;
                case InspectorKind.TypeChoice or InspectorKind.SideChoice:
                    AddObject(registry.FindObject(row.Type)!, cell, row.Side);
                    break;
                case InspectorKind.ObjectHeader:
                    ApplyObjects(FloorObjectEdits.Remove(floor, item!));
                    break;
                case InspectorKind.Check:
                    ApplyObjects(FloorObjectEdits.Replace(floor, item!, FloorObjectEdits.WithProp(item!, row.Prop, !row.On)));
                    break;
                case InspectorKind.Text:
                    _focus = $"{InspectorField}{row.Object}:{row.Prop}";
                    _buffer = row.Value;
                    break;
                case InspectorKind.Cycle:
                    ApplyObjects(FloorObjectEdits.Replace(floor, item!, FloorObjectEdits.WithProp(item!, row.Prop, NextChoice(item!, row.Prop))));
                    break;
                case InspectorKind.Pick:
                    FloorPropType kind = registry.FindObject(item!.Id)!.Entry.Props![row.Prop].Type;
                    _pending = new PendingTarget(item, row.Prop, kind, false);
                    _label = kind == FloorPropType.Edge ? _settings.Inspector.PickEdge : _settings.Inspector.PickCell;
                    break;
            }

            return true;
        }

        return false;
    }

    /// <summary>The value after an object's current one for an enum, or for the mob of a combat.</summary>
    /// <param name="item">The object.</param>
    /// <param name="prop">The property.</param>
    /// <returns>The next value, going round to the first.</returns>
    private object NextChoice(FloorObject item, string prop)
    {
        string[] values = prop == "mob"
            ? [FloorOptions.RandomMob, .. _mobs.Select(mob => mob.Id)]
            : _data.FloorRegistry.FindObject(item.Id)!.Entry.Props![prop].Values!;
        int at = Array.IndexOf(values, item.Get<string>(prop));
        return values[(at + 1) % values.Length];
    }

    /// <summary>Puts a new object of a type on the selected cell, or asks for the cell or side it needs first.</summary>
    /// <param name="type">The type.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="side">The side, for an object that goes on one.</param>
    private void AddObject(FloorObjectType type, (int X, int Y) cell, Facing? side)
    {
        _adding = InspectorAddState.Closed;
        (FloorObject item, string? target, FloorPropType kind) = FloorObjectEdits.NewObject(type, cell.X, cell.Y, side);
        if (target is not null)
        {
            _pending = new PendingTarget(item, target, kind, true);
            _label = kind == FloorPropType.Edge ? _settings.Inspector.PickEdge : _settings.Inspector.PickCell;
            return;
        }

        ApplyObjects(FloorObjectEdits.Add(_editor!.ToFile(), item, _data.FloorRegistry), true);
    }

    /// <summary>Gives a waiting object the cell or side clicked, and puts it on the floor if it is new.</summary>
    /// <param name="pending">The object and the property.</param>
    /// <param name="column">The grid column clicked.</param>
    /// <param name="row">The grid row clicked.</param>
    private void ResolvePending(PendingTarget pending, int column, int row)
    {
        if (_editor is not { } editor)
            return;

        (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, column, row);
        if (!editor.InFloor(x, y))
            return;

        object value = pending.Kind == FloorPropType.Point
            ? new DungeonPoint(x, y)
            : DungeonEdgeMark.Of(x, y, NearestSide(_view.Cell(GridArea, column, row), _pointer));
        FloorObject changed = FloorObjectEdits.WithProp(pending.Item, pending.Prop, value);
        FloorDocument floor = editor.ToFile();
        _pending = null;
        ApplyObjects(pending.IsNew ? FloorObjectEdits.Add(floor, changed, _data.FloorRegistry) : FloorObjectEdits.Replace(floor, pending.Item, changed), pending.IsNew);
    }

    /// <summary>Changes the text of the inspector's field being typed in.</summary>
    private void EditInspectorText()
    {
        string[] parts = (_focus ?? "").Split(':', 3);
        List<InspectedObject> objects = CellObjects;
        if (_editor is not { } editor || parts.Length != 3 || !int.TryParse(parts[1], out int index) || index < 0 || index >= objects.Count)
            return;

        FloorObject item = objects[index].Object;
        FloorPropType kind = _data.FloorRegistry.FindObject(item.Id)!.Entry.Props![parts[2]].Type;
        object value = _buffer;
        if (kind == FloorPropType.Int)
        {
            if (!int.TryParse(_buffer, out int number))
                return;

            value = number;
        }

        ApplyObjects(FloorObjectEdits.Replace(editor.ToFile(), item, FloorObjectEdits.WithProp(item, parts[2], value)));
    }

    /// <summary>Makes a changed floor file the floor on the grid, if the registry's rules allow it.</summary>
    /// <param name="after">The floor as it would be.</param>
    /// <param name="adds">Whether the change adds an object, which is refused if reading the floor back drops it.</param>
    /// <returns>Whether the change was made; if not, the label says why.</returns>
    private bool ApplyObjects(FloorDocument after, bool adds = false)
    {
        if (_editor is not { } editor || _loadedFile is not { } file)
            return false;

        FloorDocument before = editor.ToFile();
        if (FloorObjectEdits.Problem(before, after, _data.FloorRegistry) is { } problem)
        {
            _label = problem.ToUpperInvariant();
            return false;
        }

        FloorEditor next = FloorEditor.From(after, _data.FloorRegistry);
        if (adds && next.ToFile().Objects.Length <= before.Objects.Length)
        {
            _label = _settings.Text.Refused;
            return false;
        }

        _edits.Replace(file, next);
        _editor = next;
        _label = "";
        return true;
    }

    /// <summary>Draws the inspector.</summary>
    private void DrawInspector()
    {
        float size = ComponentRowHeight * _settings.PanelTextFraction;
        foreach (InspectorRow row in InspectorRows)
        {
            float textTop = row.Area.Center.Y - size * _font.LineHeightFraction / 2;
            Color dim = _settings.LeftColumnTextColor * (row.Enabled ? 1f : 0.4f);
            switch (row.Kind)
            {
                case InspectorKind.Heading:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size * 1.1f, _settings.LeftColumnTextColor, row.Area.Width);
                    _art.Rect(_sprites, new Rectangle(row.Area.X, row.Area.Bottom - 1, row.Area.Width, 2), _settings.IconOutlineColor);
                    break;
                case InspectorKind.Info:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim * 0.75f, row.Area.Width * 2 / 5);
                    _font.DrawLeft(_sprites, row.Value, new Vector2(row.Area.X + row.Area.Width * 2 / 5, textTop), size, dim, row.Area.Width * 3 / 5);
                    break;
                case InspectorKind.ObjectHeader:
                    _font.DrawLeft(_sprites, row.Label.ToUpperInvariant(), new Vector2(row.Area.X, textTop), size, dim, row.Area.Width - row.Button.Width - 4);
                    DrawInspectorButton(row.Button, "x", true);
                    break;
                case InspectorKind.Check:
                    if (row.On)
                        _rounded.Fill(_sprites, row.Button, 0, _settings.CheckColor);
                    _rounded.Outline(_sprites, row.Button, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Button.Right + 7, textTop), size, dim, row.Area.Right - row.Button.Right - 7);
                    break;
                case InspectorKind.Text:
                    bool focused = _focus == $"{InspectorField}{row.Object}:{row.Prop}";
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim, row.Button.X - row.Area.X - 4);
                    Rectangle field = Inset(row.Button);
                    _rounded.Fill(_sprites, field, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, field, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, focused ? _buffer + "_" : row.Value, new Vector2(field.X + 3, textTop), size, _settings.TextColor, field.Width - 6);
                    if (focused)
                        DrawGlow(field);
                    break;
                case InspectorKind.Cycle or InspectorKind.Pick:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim, row.Button.X - row.Area.X - 4);
                    bool waiting = _pending is { } pending && pending.Prop == row.Prop && !pending.IsNew;
                    DrawInspectorButton(Inset(row.Button), row.Value.ToUpperInvariant(), true, waiting);
                    break;
                case InspectorKind.Add:
                    DrawInspectorButton(row.Button, row.Label, true);
                    break;
                case InspectorKind.TypeChoice or InspectorKind.SideChoice:
                    DrawInspectorButton(row.Button, row.Label, row.Enabled);
                    break;
            }
        }
    }

    /// <summary>Shrinks a row's area a little, to leave a gap round the field drawn in it.</summary>
    /// <param name="area">The area.</param>
    /// <returns>The smaller area.</returns>
    private static Rectangle Inset(Rectangle area) => new(area.X + 1, area.Y + 2, Math.Max(1, area.Width - 2), Math.Max(1, area.Height - 4));

    /// <summary>Draws a button of the inspector, lighter under the pointer.</summary>
    /// <param name="area">The button.</param>
    /// <param name="words">The words on it.</param>
    /// <param name="enabled">Whether it works.</param>
    /// <param name="chosen">Whether it is the one being answered.</param>
    private void DrawInspectorButton(Rectangle area, string words, bool enabled, bool chosen = false)
    {
        Color fill = chosen ? _settings.FocusColor : !enabled ? _settings.ControlColor * 0.4f : !Asking && area.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor;
        _rounded.Fill(_sprites, area, 3, fill);
        _controlFont.DrawMiddle(_sprites, words, area.Center.ToVector2(), area.Height * _settings.ControlTextFraction,
            _settings.ControlTextColor * (enabled ? 1f : 0.45f), area.Width - 6);
    }
}
