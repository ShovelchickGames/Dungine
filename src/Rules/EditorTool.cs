// 261208_code
// 261208_documentation

namespace Dungine.Rules;

/// <summary>What became of using a tool on a square.</summary>
internal enum ToolResult
{
    /// <summary>The square now has, or no longer has, what the tool places.</summary>
    Done,
    /// <summary>The tool places something on a side, and no side is ticked.</summary>
    NoSide,
    /// <summary>It cannot go on that square.</summary>
    Refused,
}

/// <summary>
/// The option picked in the Dungeon Crawler Map Editor before a square, to be put on each square clicked after it. It needs
/// nothing but the floor, so it is tested without a screen.
/// </summary>
/// <param name="Option">The option's name, or, for a compass, its kind: a kind of door or the light source.</param>
/// <param name="IsCompass">Whether the option is set on a square's sides.</param>
/// <param name="Sides">The letters of the sides ticked, for a compass.</param>
/// <param name="Mob">The mob picked, for a combat.</param>
internal sealed record EditorTool(string Option, bool IsCompass, string Sides = "", string Mob = FloorOptions.RandomMob)
{
    /// <summary>The option names of the ticked sides of a compass.</summary>
    private IEnumerable<string> SideOptions => Enum.GetValues<Facing>()
        .Where(side => Sides.Contains(FloorOptions.Letter(side)))
        .Select(side => FloorOptions.ForSide(Option, side));

    /// <summary>Says whether the tool holds an option of the panel: its own, or a ticked side of its compass.</summary>
    /// <param name="option">The option's name.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool Holds(string option) => IsCompass ? SideOptions.Contains(option) : option == Option;

    /// <summary>The tool with a side ticked or unticked.</summary>
    /// <param name="side">The side.</param>
    /// <returns>The tool.</returns>
    public EditorTool Flip(Facing side) => this with { Sides = FloorOptions.FlipTorch(Sides, side) };

    /// <summary>
    /// Paints a drag: every square on the line between two squares is given the tool's option, or has it taken off. A square
    /// where it cannot go is passed over. Only for an option that is simply on or off.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="from">The square the pointer was on.</param>
    /// <param name="to">The square it is on now; either may be off the floor.</param>
    /// <param name="on">Whether the drag adds the option or takes it off.</param>
    public void Paint(FloorEditor floor, (int X, int Y) from, (int X, int Y) to, bool on)
    {
        // A fast drag skips squares between updates, so the line is filled in.
        int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
        for (int i = 0; i <= steps; i++)
        {
            int x = steps == 0 ? to.X : from.X + (int)MathF.Round((to.X - from.X) * (float)i / steps);
            int y = steps == 0 ? to.Y : from.Y + (int)MathF.Round((to.Y - from.Y) * (float)i / steps);
            if (floor.InFloor(x, y) && floor.IsOn(Option, x, y) != on)
                floor.Toggle(Option, x, y);
        }
    }

    /// <summary>
    /// Uses the tool on a square. A square that already has what the tool places loses it, except that a message or comment
    /// is kept, so that its words are not lost, and a combat with another mob takes the tool's. For a compass, the ticked
    /// sides are all removed if the square has them all, and otherwise the missing ones are added.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="doorStyle">The style picked for visible two-way doors.</param>
    /// <returns>What became of it.</returns>
    public ToolResult Apply(FloorEditor floor, int x, int y, DungeonDoorStyle doorStyle = DungeonDoorStyle.Arched)
    {
        if (IsCompass)
        {
            string[] options = [.. SideOptions];
            if (options.Length == 0)
                return ToolResult.NoSide;

            bool all = options.All(option => floor.IsOn(option, x, y));
            var result = ToolResult.Done;
            foreach (string option in options.Where(option => floor.IsOn(option, x, y) == all))
                if (!floor.Toggle(option, x, y, doorStyle))
                    result = ToolResult.Refused;
            return result;
        }

        bool on = floor.IsOn(Option, x, y);
        if (on && FloorOptions.WithText.Contains(Option))
            return ToolResult.Done;

        if (Option == FloorOptions.Combat && !(on && floor.TextOf(Option, x, y) == Mob))
        {
            if (!on && !floor.Toggle(Option, x, y))
                return ToolResult.Refused;

            floor.SetText(Option, x, y, Mob);
            return ToolResult.Done;
        }

        return floor.Toggle(Option, x, y) ? ToolResult.Done : ToolResult.Refused;
    }
}
