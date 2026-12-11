// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>A wall on one side of a square in an animation.</summary>
/// <param name="X">The square's column.</param>
/// <param name="Y">The square's row.</param>
/// <param name="Side">N, E, S or W.</param>
/// <param name="Color">The wall's colour, or null for the animation's wall colour.</param>
internal readonly record struct DemoEdge(int X, int Y, char Side, Color? Color);

/// <summary>Letters on a square in an animation.</summary>
/// <param name="X">The square's column.</param>
/// <param name="Y">The square's row.</param>
/// <param name="Text">The letters.</param>
/// <param name="Color">The square's fill under them, if any.</param>
internal readonly record struct DemoMark(int X, int Y, string Text, Color? Color);

/// <summary>Everything an animation shows at one moment of its loop.</summary>
internal sealed class TutorialDemoState
{
    /// <summary>The colour of each filled square.</summary>
    public Dictionary<(int X, int Y), Color> Cells { get; } = [];

    /// <summary>The walls.</summary>
    public List<DemoEdge> Edges { get; } = [];

    /// <summary>The letters.</summary>
    public List<DemoMark> Marks { get; } = [];

    /// <summary>The preview rectangle: column, row, width and height in cells.</summary>
    public Rectangle? Ghost { get; private set; }

    /// <summary>The squares with light round them.</summary>
    public List<(int X, int Y)> Selected { get; } = [];

    /// <summary>The lines between two squares: from column and row, to column and row.</summary>
    public List<(int X, int Y, int X2, int Y2)> Links { get; } = [];

    /// <summary>The narration.</summary>
    public string Label { get; private set; } = "";

    /// <summary>The tool shown.</summary>
    public string Tool { get; private set; } = "";

    /// <summary>Whether the animation has a pointer at all: one with no <c>move</c> step shows none.</summary>
    public bool ShowsPointer { get; private set; }

    /// <summary>Where the pointer is, in cells (a fraction is a place inside a cell).</summary>
    public Vector2 Pointer { get; private set; }

    /// <summary>How long ago each recent click was, and where.</summary>
    public List<(double Age, Vector2 Place)> Clicks { get; } = [];

    /// <summary>Works out what an animation shows a moment into its loop, by applying its steps from the start.</summary>
    /// <param name="demo">The animation.</param>
    /// <param name="moment">The seconds since the loop began; it wraps round at the loop's length.</param>
    /// <param name="clickSeconds">How long a click stays in <see cref="Clicks"/>.</param>
    /// <returns>The state at that moment.</returns>
    public static TutorialDemoState At(TutorialDemo demo, double moment, double clickSeconds)
    {
        moment = moment % demo.Seconds;
        var state = new TutorialDemoState { Tool = demo.Tool ?? "" };
        List<TutorialStep> moves = [.. demo.Steps.Where(step => step.Do == "move")];
        foreach (TutorialStep step in demo.Steps)
        {
            if (step.At <= moment)
                state.Apply(step, moment, clickSeconds, moves);
        }

        state.Pointer = PointerAt(moves, moment);
        state.ShowsPointer = moves.Count > 0;
        return state;
    }

    /// <summary>Plays one step of an animation into what it shows: fills, walls, marks and the like.</summary>
    /// <param name="step">The step.</param>
    /// <param name="moment">The moment, in seconds into the loop.</param>
    /// <param name="clickSeconds">How long a click's ring spreads.</param>
    /// <param name="moves">The <c>move</c> steps, in time order.</param>
    private void Apply(TutorialStep step, double moment, double clickSeconds, IReadOnlyList<TutorialStep> moves)
    {
        (int x, int y) = ((int)Math.Floor(step.X ?? 0), (int)Math.Floor(step.Y ?? 0));
        switch (step.Do)
        {
            case "fill":
                Cells[(x, y)] = step.Color!.Value;
                break;
            case "unfill":
                Cells.Remove((x, y));
                break;
            case "edge":
                Edges.RemoveAll(edge => edge.X == x && edge.Y == y && edge.Side == step.Side![0]);
                Edges.Add(new DemoEdge(x, y, step.Side![0], step.Color));
                break;
            case "unedge":
                Edges.RemoveAll(edge => edge.X == x && edge.Y == y && edge.Side == step.Side![0]);
                break;
            case "mark":
                Marks.RemoveAll(mark => mark.X == x && mark.Y == y);
                Marks.Add(new DemoMark(x, y, step.Text ?? "", step.Color));
                break;
            case "unmark":
                Marks.RemoveAll(mark => mark.X == x && mark.Y == y);
                break;
            case "ghost":
                GhostFrom(step);
                break;
            case "select":
                if (!Selected.Contains((x, y)))
                    Selected.Add((x, y));
                break;
            case "unselect":
                Selected.Remove((x, y));
                break;
            case "link":
                Links.Add((x, y, (int)Math.Floor(step.X2 ?? 0), (int)Math.Floor(step.Y2 ?? 0)));
                break;
            case "unlink":
                Links.RemoveAll(link => link.X == x && link.Y == y);
                break;
            case "label":
                Label = step.Text ?? "";
                break;
            case "tool":
                Tool = step.Text ?? "";
                break;
            case "click":
                if (moment - step.At < clickSeconds)
                    Clicks.Add((moment - step.At, PointerAt(moves, step.At)));
                break;
            case "clear":
                Cells.Clear();
                Edges.Clear();
                Marks.Clear();
                Selected.Clear();
                Links.Clear();
                Ghost = null;
                break;
        }
    }

    /// <summary>Sets the rectangle being dragged out from a step, or clears it for a step with no size.</summary>
    /// <param name="step">The step.</param>
    private void GhostFrom(TutorialStep step) =>
        Ghost = step.Width is 0 || step.Height is 0
            ? null
            : new Rectangle((int)Math.Floor(step.X ?? 0), (int)Math.Floor(step.Y ?? 0), (int)(step.Width ?? 1), (int)(step.Height ?? 1));

    /// <summary>Where the pointer is between its <c>move</c> steps: still before the first, easing from one to the next, still after the last.</summary>
    /// <param name="moves">The <c>move</c> steps, in time order.</param>
    /// <param name="moment">The moment.</param>
    /// <returns>The place, in cells.</returns>
    public static Vector2 PointerAt(IReadOnlyList<TutorialStep> moves, double moment)
    {
        if (moves.Count == 0)
            return Vector2.Zero;
        Vector2 Place(TutorialStep step) => new((float)step.X!.Value, (float)step.Y!.Value);
        if (moment <= moves[0].At)
            return Place(moves[0]);
        for (int i = 1; i < moves.Count; i++)
        {
            if (moment > moves[i].At)
                continue;
            double span = moves[i].At - moves[i - 1].At;
            float t = span <= 0 ? 1 : (float)((moment - moves[i - 1].At) / span);
            t = t * t * (3 - 2 * t);
            return Vector2.Lerp(Place(moves[i - 1]), Place(moves[i]), t);
        }

        return Place(moves[^1]);
    }
}
