// 261211_code
// 261211_documentation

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

/// <summary>Which way a door swings when the party opens it.</summary>
internal enum DoorSwing
{
    /// <summary>Away from the party, into the square it is walking to.</summary>
    Away,
    /// <summary>Toward the party, into the square it is walking from.</summary>
    Toward,
}

/// <summary>Torches, writing and the swing of the face of a door as seen from one square.</summary>
/// <param name="LeftTorch">A torch on the left of the door.</param>
/// <param name="RightTorch">A torch on the right of the door.</param>
/// <param name="Text">The writing on the door.</param>
/// <param name="Ink">The colour of the writing, as <c>#RRGGBB</c>.</param>
/// <param name="Opens">
/// <see cref="Inward"/> if the door swings into the square it is seen from, <see cref="Outward"/> if it swings away from it, or
/// empty to leave it to the party's way: away from the party.
/// </param>
internal sealed record DoorDetails(bool LeftTorch = false, bool RightTorch = false, string Text = "", string Ink = "#FFFFFF", string Opens = "")
{
    /// <summary>The door swings into the square it is seen from.</summary>
    internal const string Inward = "inward";

    /// <summary>The door swings away from the square it is seen from.</summary>
    internal const string Outward = "outward";

    /// <summary>Tells whether a value names a way of opening, or none.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for <see cref="Inward"/>, <see cref="Outward"/> or empty.</returns>
    internal static bool IsOpens(string value) => value is "" or Inward or Outward;

    /// <summary>Reads an ink colour, written as six hex digits with or without a <c>#</c> before them.</summary>
    /// <param name="value">The colour as written.</param>
    /// <param name="rgb">The colour as <c>0xRRGGBB</c>, or 0 if it cannot be read.</param>
    /// <returns><see langword="true"/> if it can be read.</returns>
    internal static bool TryInk(string value, out uint rgb)
    {
        ReadOnlySpan<char> digits = value.AsSpan();
        if (digits.StartsWith("#"))
            digits = digits[1..];
        rgb = 0;
        return digits.Length == 6 && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }

    /// <summary>Reads the details of a door from a <c>doorDetails</c> object, with the defaults for what it does not have.</summary>
    /// <param name="item">The object.</param>
    /// <returns>The details.</returns>
    internal static DoorDetails From(FloorObject item) =>
        new(item.Get<bool>("leftTorch"), item.Get<bool>("rightTorch"), item.Get<string>("text") ?? "", item.Get<string>("ink") ?? "#FFFFFF",
            item.Get<string>("opens") ?? "");
}
