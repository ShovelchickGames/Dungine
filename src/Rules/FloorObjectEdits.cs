// 261211_code
// 261211_documentation

using System.Text.RegularExpressions;

namespace Dungine.Rules;

/// <summary>An object shown for a cell, and whether it is only the far end of another cell's warp.</summary>
/// <param name="Object">The object.</param>
/// <param name="Mirrored">Whether the object is on another cell and names this one; it is changed there.</param>
internal sealed record InspectedObject(FloorObject Object, bool Mirrored);

/// <summary>
/// Changes to the objects of a floor file, made from what the registry says an object is, so a new kind of object in
/// <c>Objects.json</c> can be added, edited and removed with no code of its own. Every change makes a new file; the editor
/// reads it back. It needs nothing but the data, so it is tested without a screen.
/// </summary>
internal static partial class FloorObjectEdits
{
    /// <summary>The objects shown for a cell: those on it, and the warps that end on it.</summary>
    /// <param name="floor">The floor file.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <returns>The objects, in the file's order.</returns>
    public static List<InspectedObject> At(FloorDocument floor, int x, int y)
    {
        var cell = new DungeonPoint(x, y);
        List<InspectedObject> found = [];
        foreach (FloorObject item in floor.Objects)
        {
            if (item.Cell == cell)
                found.Add(new InspectedObject(item, false));
            else if (item.Id == "warp" && item.Get<DungeonPoint>("to") == cell)
                found.Add(new InspectedObject(item, true));
        }

        return found;
    }

    /// <summary>The words that name an object type or a property: its id with a space before each capital, such as "Magic Seal".</summary>
    /// <param name="id">The id, such as <c>magicSeal</c>.</param>
    /// <returns>The name.</returns>
    public static string NameOf(string id)
    {
        string spaced = CapitalLetter().Replace(id, " $1").Trim();
        return spaced.Length == 0 ? spaced : char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }

    /// <summary>Finds each capital letter, for <see cref="NameOf"/> to put a space before.</summary>
    /// <returns>The expression.</returns>
    [GeneratedRegex("([A-Z])")]
    private static partial Regex CapitalLetter();

    /// <summary>Whether a new object of a type can go on a cell or side, given what is there.</summary>
    /// <param name="type">The type.</param>
    /// <param name="existing">The objects of the cell.</param>
    /// <param name="side">The side, for an object that goes on one.</param>
    /// <returns><see langword="false"/> if the type holds one at most and one is already there.</returns>
    public static bool CanAdd(FloorObjectType type, IEnumerable<InspectedObject> existing, Facing? side = null) =>
        !type.Entry.Unique || !existing.Any(item => !item.Mirrored && item.Object.Id == type.Id && (side is null || item.Object.Side == side));

    /// <summary>Makes a new object with a value for each property it cannot do without (a combat's mob starts as the random one) and a pick still to make.</summary>
    /// <param name="type">The type.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side, for an object that goes on one.</param>
    /// <returns>The object, and the first required property that names a cell or a side, which only a click on the grid can give.</returns>
    public static (FloorObject Object, string? Target, FloorPropType TargetKind) NewObject(FloorObjectType type, int x, int y, Facing? side)
    {
        var props = new Dictionary<string, object>();
        string? target = null;
        FloorPropType kind = FloorPropType.Point;
        foreach ((string name, RegistryPropEntry prop) in type.Entry.Props ?? [])
        {
            if (!prop.Required)
                continue;

            switch (prop.Type)
            {
                case FloorPropType.String: props[name] = name == "mob" ? FloorOptions.RandomMob : ""; break;
                case FloorPropType.Bool: props[name] = false; break;
                case FloorPropType.Int: props[name] = 0; break;
                case FloorPropType.Enum: props[name] = prop.Values![0]; break;
                default:
                    if (target is null)
                    {
                        target = name;
                        kind = prop.Type;
                    }

                    break;
            }
        }

        return (new FloorObject(type.Id, x, y, side, props.Count == 0 ? null : props), target, kind);
    }

    /// <summary>An object with a property set.</summary>
    /// <param name="item">The object.</param>
    /// <param name="name">The property.</param>
    /// <param name="value">The value, of the kind the property's type says.</param>
    /// <returns>The changed copy.</returns>
    public static FloorObject WithProp(FloorObject item, string name, object value)
    {
        var props = new Dictionary<string, object>(item.Props ?? new Dictionary<string, object>()) { [name] = value };
        return item with { Props = props };
    }

    /// <summary>The floor with an object added.</summary>
    /// <param name="floor">The floor file.</param>
    /// <param name="item">The object.</param>
    /// <param name="registry">The registry, which orders the objects.</param>
    /// <returns>The new file.</returns>
    public static FloorDocument Add(FloorDocument floor, FloorObject item, FloorRegistry registry) =>
        floor with { Objects = FloorDocument.Sorted([.. floor.Objects, item], registry) };

    /// <summary>The floor without an object.</summary>
    /// <param name="floor">The floor file.</param>
    /// <param name="item">The object.</param>
    /// <returns>The new file.</returns>
    public static FloorDocument Remove(FloorDocument floor, FloorObject item)
    {
        List<FloorObject> objects = [.. floor.Objects];
        objects.Remove(item);
        return floor with { Objects = [.. objects] };
    }

    /// <summary>The floor with one object replaced by a changed copy, in the same place in the file.</summary>
    /// <param name="floor">The floor file.</param>
    /// <param name="old">The object as it is.</param>
    /// <param name="changed">The object as it should be.</param>
    /// <returns>The new file.</returns>
    public static FloorDocument Replace(FloorDocument floor, FloorObject old, FloorObject changed)
    {
        FloorObject[] objects = [.. floor.Objects];
        int index = Array.IndexOf(objects, old);
        if (index >= 0)
            objects[index] = changed;

        return floor with { Objects = objects };
    }

    /// <summary>Says why a changed floor would not do, if it would not. A floor that was not valid before is not blamed for it.</summary>
    /// <param name="before">The floor file as it was.</param>
    /// <param name="after">The floor file as it would be.</param>
    /// <param name="registry">The registry the file is checked against.</param>
    /// <returns>The reason, or <see langword="null"/> if the change is fine.</returns>
    public static string? Problem(FloorDocument before, FloorDocument after, FloorRegistry registry)
    {
        try
        {
            after.Validate("", null, registry);
            return null;
        }
        catch (InvalidDataException problem)
        {
            try
            {
                before.Validate("", null, registry);
            }
            catch (InvalidDataException)
            {
                return null;
            }

            return problem.Message.TrimStart(':', ' ');
        }
    }
}
