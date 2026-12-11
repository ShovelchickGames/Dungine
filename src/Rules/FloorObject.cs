// 261210_code
// 261210_documentation

using System.Globalization;

namespace Dungine.Rules;

/// <summary>
/// One thing placed on a floor: a torch, a sign, a combat. It is on a cell, or on one side of a cell, and has only the
/// properties its type in the <see cref="FloorRegistry"/> lists. A cell can hold any number of objects.
/// </summary>
/// <param name="Id">The object type's id in the registry, such as <c>torch</c>.</param>
/// <param name="X">The cell's column, counted from 0 at the left.</param>
/// <param name="Y">The cell's row, counted from 0 at the top.</param>
/// <param name="Side">The side of the cell, for an object placed on a side; otherwise <see langword="null"/>.</param>
/// <param name="Props">
/// The properties by name. A value is a <see cref="string"/> (also for an enum), a <see cref="bool"/>, an <see cref="int"/>, a
/// <see cref="DungeonPoint"/> or a <see cref="DungeonEdgeMark"/>, as the property's type says.
/// </param>
internal sealed record FloorObject(string Id, int X, int Y, Facing? Side = null, IReadOnlyDictionary<string, object>? Props = null)
{
    /// <summary>The cell the object is on.</summary>
    public DungeonPoint Cell => new(X, Y);

    /// <summary>Reads a property.</summary>
    /// <typeparam name="T">The kind of value the property holds.</typeparam>
    /// <param name="name">The property's name.</param>
    /// <returns>The value, or the default of <typeparamref name="T"/> if the object does not have it.</returns>
    public T? Get<T>(string name) => Props is not null && Props.TryGetValue(name, out object? value) && value is T typed ? typed : default;

    /// <summary>Makes an object with the properties given as pairs.</summary>
    /// <param name="id">The object type's id.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side, or <see langword="null"/> for an object on a cell.</param>
    /// <param name="props">The properties.</param>
    /// <returns>The object.</returns>
    public static FloorObject Of(string id, int x, int y, Facing? side = null, params (string Name, object Value)[] props) =>
        new(id, x, y, side, props.Length == 0 ? null : props.ToDictionary(prop => prop.Name, prop => prop.Value));

    /// <inheritdoc/>
    public bool Equals(FloorObject? other) => other is not null && Id == other.Id && X == other.X && Y == other.Y && Side == other.Side
        && (Props ?? Empty).Count == (other.Props ?? Empty).Count
        && (Props ?? Empty).All(prop => (other.Props ?? Empty).TryGetValue(prop.Key, out object? value) && prop.Value.Equals(value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Id, X, Y, Side, Props?.Count ?? 0);

    private static readonly Dictionary<string, object> Empty = [];
}

/// <summary>Torches and writing on the face of a door as seen from one square.</summary>
internal sealed record DoorDetails(bool LeftTorch = false, bool RightTorch = false, string Text = "", string Ink = "#FFFFFF")
{
    internal static bool TryInk(string value, out uint rgb)
    {
        ReadOnlySpan<char> digits = value.AsSpan();
        if (digits.StartsWith("#"))
            digits = digits[1..];
        rgb = 0;
        return digits.Length == 6 && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }

    internal static DoorDetails From(FloorObject item) =>
        new(item.Get<bool>("leftTorch"), item.Get<bool>("rightTorch"), item.Get<string>("text") ?? "", item.Get<string>("ink") ?? "#FFFFFF");
}
