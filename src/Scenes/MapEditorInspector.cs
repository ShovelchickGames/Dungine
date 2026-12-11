// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>What a row of the inspector is.</summary>
internal enum InspectorKind
{
    /// <summary>The heading: which cell this is.</summary>
    Heading,
    /// <summary>A fact about the cell: its floor, its ceiling, a side.</summary>
    Info,
    /// <summary>The title of an object, with the button that removes it.</summary>
    ObjectHeader,
    /// <summary>A tick box for a property that is true or false.</summary>
    Check,
    /// <summary>A box to type a property in.</summary>
    Text,
    /// <summary>A button that goes to the next of the values a property can have.</summary>
    Cycle,
    /// <summary>A button that asks for a click on the grid to name a cell or a side.</summary>
    Pick,
    /// <summary>The button that opens the list of object types to add.</summary>
    Add,
    /// <summary>One object type in the list to add.</summary>
    TypeChoice,
    /// <summary>One side to put a new object on.</summary>
    SideChoice,
}

/// <summary>Where the "add an object" part of the inspector has got to.</summary>
internal enum InspectorAddState
{
    /// <summary>Only the Add button shows.</summary>
    Closed,
    /// <summary>The list of types shows.</summary>
    ChoosingType,
    /// <summary>The four sides of the cell show, for a type that goes on a side.</summary>
    ChoosingSide,
}

/// <summary>One row of the inspector, with where it is and what a click on it does.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Area">The whole row.</param>
/// <param name="Label">Its words on the left.</param>
/// <param name="Value">The value shown, as text.</param>
/// <param name="Button">The part that takes a click: the box, field or button; empty for a row that does not.</param>
/// <param name="Object">The index in the cell's objects of the object it belongs to, or -1.</param>
/// <param name="Prop">The property it shows or changes.</param>
/// <param name="Type">The object type it adds, for a type row.</param>
/// <param name="Side">The side it adds on, for a side row.</param>
/// <param name="On">Whether a tick box is ticked.</param>
/// <param name="Enabled">Whether a click on it does anything.</param>
internal sealed record InspectorRow(
    InspectorKind Kind, Rectangle Area, string Label, string Value = "", Rectangle Button = default, int Object = -1,
    string Prop = "", string Type = "", Facing? Side = null, bool On = false, bool Enabled = true);

/// <summary>
/// Lays out the inspector of the Dungeon Crawler Map Editor, the right column's form for the selected cell: what it is made
/// of, and a form for each object on it, built from the properties the registry lists for the object's type. It needs
/// nothing but the data and numbers.
/// </summary>
internal static class MapEditorInspector
{
    /// <summary>Lays out the rows.</summary>
    /// <param name="body">The space for them.</param>
    /// <param name="rowHeight">The height of a row.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="registry">The registry that says what the objects are.</param>
    /// <param name="objects">The objects of the cell.</param>
    /// <param name="state">How far adding an object has got.</param>
    /// <param name="addType">The type being added, once a side is asked for.</param>
    /// <param name="text">The words.</param>
    /// <param name="sides">The letters of the sides, north first.</param>
    /// <param name="mobName">The words for a mob's id.</param>
    /// <returns>The rows, top to bottom; those that do not fit the body are left out.</returns>
    public static List<InspectorRow> Build(Rectangle body, int rowHeight, FloorEditor editor, int x, int y, FloorRegistry registry,
        IReadOnlyList<InspectedObject> objects, InspectorAddState state, string? addType, MapEditorInspectorText text, string[] sides,
        Func<string, string> mobName)
    {
        var rows = new List<InspectorRow>();
        int top = body.Y;
        const int gap = 4;
        int labelWidth = body.Width * 2 / 5;

        Rectangle Row()
        {
            var area = new Rectangle(body.X, top, body.Width, rowHeight);
            top += rowHeight + gap;
            return area;
        }

        Rectangle Right(Rectangle row) => new(row.X + labelWidth, row.Y, row.Width - labelWidth, row.Height);

        rows.Add(new InspectorRow(InspectorKind.Heading, Row(), text.Cell.Replace("{0}", x.ToString()).Replace("{1}", y.ToString())));
        rows.Add(new InspectorRow(InspectorKind.Info, Row(), text.Floor, MapEditorPalette.NameOf(editor.TileAt(x, y))));
        rows.Add(new InspectorRow(InspectorKind.Info, Row(), text.Ceiling, MapEditorPalette.NameOf(editor.CeilingTileAt(x, y))));
        foreach (Facing side in Enum.GetValues<Facing>())
            rows.Add(new InspectorRow(InspectorKind.Info, Row(), text.Sides[(int)side], MapEditorPalette.NameOf(editor.EdgeTileAt(x, y, side))));

        rows.Add(new InspectorRow(InspectorKind.Heading, Row(), text.Objects));
        if (objects.Count == 0)
            rows.Add(new InspectorRow(InspectorKind.Info, Row(), text.NoObjects));

        for (int index = 0; index < objects.Count; index++)
        {
            (FloorObject item, bool mirrored) = (objects[index].Object, objects[index].Mirrored);
            Rectangle header = Row();
            string title = FloorObjectEdits.NameOf(item.Id) + (item.Side is { } side ? $" {sides[(int)side]}" : "");
            if (mirrored)
                title = text.WarpFrom.Replace("{0}", item.X.ToString()).Replace("{1}", item.Y.ToString());
            rows.Add(new InspectorRow(InspectorKind.ObjectHeader, header, title, Button: new Rectangle(header.Right - rowHeight, header.Y, rowHeight, rowHeight), Object: index));
            if (mirrored || registry.FindObject(item.Id)?.Entry.Props is not { } props)
                continue;

            foreach ((string name, RegistryPropEntry prop) in props)
            {
                Rectangle row = Row();
                string label = FloorObjectEdits.NameOf(name);
                object? value = item.Props?.GetValueOrDefault(name);
                switch (prop.Type)
                {
                    case FloorPropType.Bool:
                        rows.Add(new InspectorRow(InspectorKind.Check, row, label, Button: new Rectangle(row.X, row.Y + 3, rowHeight - 6, rowHeight - 6),
                            Object: index, Prop: name, On: value is true));
                        break;
                    case FloorPropType.String when name == "mob":
                        rows.Add(new InspectorRow(InspectorKind.Cycle, row, label, mobName(value as string ?? FloorOptions.RandomMob), Right(row), index, name));
                        break;
                    case FloorPropType.String or FloorPropType.Int:
                        rows.Add(new InspectorRow(InspectorKind.Text, row, label, value?.ToString() ?? "", Right(row), index, name));
                        break;
                    case FloorPropType.Enum:
                        rows.Add(new InspectorRow(InspectorKind.Cycle, row, label, value as string ?? prop.Values![0], Right(row), index, name));
                        break;
                    default:
                        string shown = value switch
                        {
                            DungeonPoint point => $"{point.X}, {point.Y}",
                            DungeonEdgeMark mark => $"{mark.X}, {mark.Y} {sides[(int)mark.Side]}",
                            _ => text.NotSet,
                        };
                        rows.Add(new InspectorRow(InspectorKind.Pick, row, label, shown, Right(row), index, name));
                        break;
                }
            }
        }

        if (state == InspectorAddState.Closed)
        {
            Rectangle add = Row();
            rows.Add(new InspectorRow(InspectorKind.Add, add, text.Add, Button: add));
        }
        else if (state == InspectorAddState.ChoosingType)
        {
            foreach (FloorObjectType type in registry.Objects)
            {
                Rectangle row = Row();
                bool can = type.Entry.Placement == FloorPlacement.Side
                    ? Enum.GetValues<Facing>().Any(side => FloorObjectEdits.CanAdd(type, objects, side))
                    : FloorObjectEdits.CanAdd(type, objects);
                rows.Add(new InspectorRow(InspectorKind.TypeChoice, row, FloorObjectEdits.NameOf(type.Id).ToUpperInvariant(), Button: row, Type: type.Id, Enabled: can));
            }
        }
        else if (registry.FindObject(addType ?? "") is { } adding)
        {
            Rectangle row = Row();
            rows.Add(new InspectorRow(InspectorKind.Heading, row, text.WhichSide.Replace("{0}", FloorObjectEdits.NameOf(adding.Id).ToUpperInvariant())));
            Rectangle line = Row();
            int width = (line.Width - 3 * gap) / 4;
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                var button = new Rectangle(line.X + (int)side * (width + gap), line.Y, width, line.Height);
                rows.Add(new InspectorRow(InspectorKind.SideChoice, button, sides[(int)side], Button: button, Type: adding.Id, Side: side,
                    Enabled: FloorObjectEdits.CanAdd(adding, objects, side)));
            }
        }

        return [.. rows.Where(row => row.Area.Bottom <= body.Bottom)];
    }
}
