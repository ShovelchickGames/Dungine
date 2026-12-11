// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// Paints the picture of a doorway, pixel by pixel from numbers alone, so it needs no graphics device: an arch of dressed
/// stone round a door of upright planks of old wood (<see cref="WornWood"/>) with two iron strap hinges, rivets and an iron
/// ring to pull it by. Everything outside the arch is clear, so the wall it stands in shows round it.
/// </summary>
internal static class DoorArt
{
    private const int Planks = 5;

    // The doorway as parts of the picture: half the opening's width, where the arch springs from the jambs, how far it
    // rises above that, and how wide the stone round it is.
    private const float HalfWidth = 0.31f, Spring = 0.34f, Rise = 0.2f, Frame = 0.07f;

    /// <summary>Paints the doorway.</summary>
    /// <param name="size">The picture's width and height in pixels; it covers a whole side of a cell.</param>
    /// <param name="wood">The colour of the planks.</param>
    /// <param name="iron">The colour of the hinges, rivets and ring.</param>
    /// <param name="stone">The colour of the stone round the doorway.</param>
    /// <returns>The pixels, row by row from the top left, premultiplied; clear outside the doorway.</returns>
    public static Color[] Paint(int size, Color wood, Color iron, Color stone)
    {
        // Each plank is a board of its own, painted lying down and stood on end.
        int left = (int)((0.5f - HalfWidth) * size), plankWidth = (int)MathF.Ceiling(2 * HalfWidth * size / Planks);
        var dark = new Color(wood.ToVector3() * 0.3f);
        Color[][] planks = [.. Enumerable.Range(0, Planks).Select(i => WornWood.Paint(size, plankWidth, 91 + i, wood, dark))];

        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                var p = new Vector2((column + 0.5f) / size, (row + 0.5f) / size);
                if (Inside(p, 0))
                {
                    int across = Math.Clamp(column - left, 0, Planks * plankWidth - 1);
                    Vector3 colour = planks[across / plankWidth][across % plankWidth * size + row].ToVector3();
                    // The door sits back in its frame, in its shadow, more so under the arch.
                    if (!Inside(p, -0.02f))
                        colour *= 0.45f;
                    else if (!Inside(p, -0.05f))
                        colour *= p.Y < Spring ? 0.65f : 0.8f;
                    pixels[row * size + column] = new Color(Vector3.Clamp(Ironwork(p, colour, iron.ToVector3()), Vector3.Zero, Vector3.One));
                }
                else if (Inside(p, Frame))
                {
                    pixels[row * size + column] = new Color(Vector3.Clamp(Stone(p, column, row, stone.ToVector3()), Vector3.Zero, Vector3.One));
                }
            }
        }

        return pixels;
    }

    // The most of a wall's width and height a fitted door and its frame cover (the door stands on the floor).
    private const float FittedWidth = 0.86f, FittedHeight = 0.89f;

    /// <summary>The side in pixels of the square wall textures that doors are fitted onto.</summary>
    public const int WallSize = 512;

    /// <summary>Fits a door sprite onto a transparent, square wall texture, as large as the wall allows without stretching it.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="sprite">The premultiplied door sprite, including its frame.</param>
    /// <returns>A mipmapped texture that the caller owns.</returns>
    public static Texture2D FitToWall(GraphicsDevice device, Texture2D sprite) => Fit(device, sprite).Texture;

    /// <summary>Fits a door sprite onto a transparent, square wall texture, as large as the wall allows without stretching it.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="sprite">The premultiplied door sprite, including its frame.</param>
    /// <returns>The mipmapped texture, which the caller owns, and where in it the door and its frame stand.</returns>
    public static FittedDoor Fit(GraphicsDevice device, Texture2D sprite)
    {
        const int size = WallSize;
        var source = new Color[sprite.Width * sprite.Height];
        sprite.GetData(source);
        int leftEdge = sprite.Width, rightEdge = -1, topEdge = sprite.Height, bottomEdge = -1;
        for (int y = 0; y < sprite.Height; y++)
        for (int x = 0; x < sprite.Width; x++)
        {
            if (source[y * sprite.Width + x].A < 16)
                continue;
            leftEdge = Math.Min(leftEdge, x);
            rightEdge = Math.Max(rightEdge, x);
            topEdge = Math.Min(topEdge, y);
            bottomEdge = Math.Max(bottomEdge, y);
        }

        var pixels = new Color[size * size];
        Rectangle bounds = Rectangle.Empty;
        if (rightEdge >= leftEdge)
        {
            int sourceWidth = rightEdge - leftEdge + 1, sourceHeight = bottomEdge - topEdge + 1;
            float scale = Math.Min(FittedWidth * size / sourceWidth, FittedHeight * size / sourceHeight);
            int width = Math.Max(2, (int)(sourceWidth * scale)), height = Math.Max(2, (int)(sourceHeight * scale));
            bounds = new Rectangle((size - width) / 2, size - height, width, height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float sourceX = leftEdge + x * (sourceWidth - 1f) / (width - 1);
                float sourceY = topEdge + y * (sourceHeight - 1f) / (height - 1);
                int sx = (int)sourceX, sy = (int)sourceY;
                int index = sy * sprite.Width + sx;
                int nextX = sx == rightEdge ? 0 : 1, nextY = sy == bottomEdge ? 0 : sprite.Width;
                Color upper = Color.Lerp(source[index], source[index + nextX], sourceX - sx);
                Color lower = Color.Lerp(source[index + nextY], source[index + nextY + nextX], sourceX - sx);
                pixels[(size - height + y) * size + (size - width) / 2 + x] = Color.Lerp(upper, lower, sourceY - sy);
            }
        }

        return new FittedDoor(GameData.CreateMipped(device, size, size, pixels), bounds);
    }

    /// <summary>Says whether a point is in the opening, grown (or, below zero, shrunk) by a margin.</summary>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="margin">The margin.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    private static bool Inside(Vector2 p, float margin)
    {
        float half = HalfWidth + margin;
        if (MathF.Abs(p.X - 0.5f) > half)
            return false;
        if (p.Y >= Spring)
            return true;

        float x = (p.X - 0.5f) / half, y = (p.Y - Spring) / (Rise + margin);
        return x * x + y * y <= 1;
    }

    /// <summary>Colours dressed stone: blocks up the jambs and wedges round the arch, with dark joints and a lit inner edge.</summary>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="column">The pixel's column, for the grain.</param>
    /// <param name="row">The pixel's row, for the grain.</param>
    /// <param name="stone">The stone's colour.</param>
    /// <returns>The colour at the point.</returns>
    private static Vector3 Stone(Vector2 p, int column, int row, Vector3 stone)
    {
        float along = p.Y >= Spring
            ? (p.Y - Spring) / 0.165f
            : MathF.Atan2(Spring - p.Y, p.X - 0.5f) / (MathF.PI / 7);
        int block = (int)MathF.Floor(along) + (p.Y >= Spring ? 20 : p.X < 0.5f ? 40 : 60);
        float tone = 0.82f + 0.3f * WornWood.Hash(block, p.X < 0.5f ? 1 : 2, 5);
        Vector3 colour = stone * tone * (0.75f + 0.5f * WornWood.Fractal(column * 0.06f, row * 0.06f, 17));
        float fraction = along - MathF.Floor(along);
        if (fraction < 0.07f)
            colour *= 0.4f;
        if (!Inside(p, Frame - 0.008f))
            colour *= 0.5f;
        else if (Inside(p, 0.01f))
            colour *= 1.2f;
        return colour;
    }

    /// <summary>Colours the two strap hinges from the left jamb, each narrowing to a point, their rivets, and the ring on its plate.</summary>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="wood">The colour of the wood beneath.</param>
    /// <param name="iron">The iron's colour.</param>
    /// <returns>The colour at the point: the wood's where there is no iron.</returns>
    private static Vector3 Ironwork(Vector2 p, Vector3 wood, Vector3 iron)
    {
        const float hinge = 0.5f - HalfWidth, tip = 0.66f, half = 0.026f;
        foreach (float at in (ReadOnlySpan<float>)[0.42f, 0.8f])
        {
            float width = p.X < tip - 0.08f ? half : half * Math.Max(0, (tip - p.X) / 0.08f);
            float away = p.Y - at;
            if (p.X < tip && MathF.Abs(away) < width)
            {
                float rivet = new Vector2((p.X - hinge) % 0.085f - 0.045f, away).Length();
                if (p.X < tip - 0.07f && rivet < 0.012f)
                    return iron * (rivet < 0.005f ? 2.1f : 1.5f);
                return iron * (away < -width * 0.5f ? 1.3f : away > width * 0.5f ? 0.65f : 1);
            }

            // The strap's shadow on the wood.
            if (p.X < tip - 0.05f && away > 0 && away < half + 0.014f)
                wood *= 0.55f;
        }

        var plate = new Vector2(0.7f, 0.6f);
        if (MathF.Abs(p.X - plate.X) < 0.027f && MathF.Abs(p.Y - plate.Y) < 0.034f)
            return Vector2.Distance(p, plate) < 0.012f ? iron * 1.8f : iron * 0.8f;

        float ring = Vector2.Distance(p, plate + new Vector2(0, 0.055f));
        if (MathF.Abs(ring - 0.044f) < 0.01f)
            return iron * (p.Y < plate.Y + 0.045f ? 1.45f : 1.05f);
        return MathF.Abs(Vector2.Distance(p, plate + new Vector2(0.008f, 0.07f)) - 0.044f) < 0.011f ? wood * 0.55f : wood;
    }
}

/// <summary>A door fitted onto a wall texture.</summary>
/// <param name="Texture">The wall-sized texture, clear except where the door stands.</param>
/// <param name="Bounds">Where the door and its frame stand in the texture, in pixels.</param>
internal readonly record struct FittedDoor(Texture2D Texture, Rectangle Bounds);

/// <summary>
/// What a door picture is made of, read from the <c>.json</c> file beside it, so a door can be taken apart into its frame and
/// the leaves that swing.
/// </summary>
/// <param name="Leaves">1 for a single door, 2 for a double door whose leaves meet in the middle.</param>
/// <param name="Hinge">The side of a single door its hinges are on, <c>left</c> or <c>right</c> as the picture is seen; a double door's hinges are on its outer edges.</param>
/// <param name="FrameTop">How thick the frame is above the leaves, as a part of the picture's height.</param>
/// <param name="FrameSide">How thick the frame is at each side of the leaves, as a part of the picture's width.</param>
internal sealed record DoorShape(int Leaves = 1, string Hinge = "left", float FrameTop = 0.08f, float FrameSide = 0.1f)
{
    /// <summary>Checks the shape.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>This shape.</returns>
    /// <exception cref="InvalidDataException">The shape is not one a door can have.</exception>
    public DoorShape Validate(string file)
    {
        if (Leaves is not (1 or 2) || Hinge is not ("left" or "right") || !float.IsFinite(FrameTop) || FrameTop is <= 0 or >= 0.5f
            || !float.IsFinite(FrameSide) || FrameSide is <= 0 or >= 0.4f)
            throw new InvalidDataException($"{file}: a door needs \"leaves\" 1 or 2, a \"hinge\" of left or right, a \"frameTop\" below 0.5 and a \"frameSide\" below 0.4, both above 0.");
        return this;
    }
}

/// <summary>Where the leaves of a door stand in its wall, in parts of the wall's width and height.</summary>
/// <param name="Spans">Where each leaf starts and ends across the wall, from 0 to 1, from the left as seen.</param>
/// <param name="HingeAtStart">Whether each leaf's hinge is at its start, the left as seen, and not at its end.</param>
/// <param name="Top">Where the leaves' tops are down the wall, from 0 (the top) to 1; they reach the floor.</param>
internal sealed record DoorLayout((float Start, float End)[] Spans, bool[] HingeAtStart, float Top);

/// <summary>A fitted door cut into its frame and its leaves, to swing the leaves open.</summary>
internal sealed class DoorPieces : IDisposable
{
    /// <summary>The frame alone, wall-sized, clear where the leaves stand.</summary>
    public Texture2D Frame { get; }

    /// <summary>The leaves, from the left as seen.</summary>
    public Texture2D[] Leaves { get; }

    /// <summary>Where the leaves stand in the wall.</summary>
    public DoorLayout Layout { get; }

    /// <summary>Keeps the pieces <see cref="Cut"/> made.</summary>
    /// <param name="frame">The frame alone.</param>
    /// <param name="leaves">The leaves, from the left as seen.</param>
    /// <param name="layout">Where the leaves stand.</param>
    private DoorPieces(Texture2D frame, Texture2D[] leaves, DoorLayout layout)
    {
        Frame = frame;
        Leaves = leaves;
        Layout = layout;
    }

    /// <summary>Cuts a door apart.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="wall">A wall-sized texture or render target with the door on it.</param>
    /// <param name="bounds">Where the door and its frame stand in it, in pixels.</param>
    /// <param name="shape">What the door is made of.</param>
    /// <returns>The pieces, which the caller owns.</returns>
    public static DoorPieces Cut(GraphicsDevice device, Texture2D wall, Rectangle bounds, DoorShape shape)
    {
        int size = wall.Width;
        var pixels = new Color[size * size];
        wall.GetData(pixels);
        int side = (int)MathF.Round(shape.FrameSide * bounds.Width);
        int left = bounds.X + side, right = bounds.Right - side;
        int top = bounds.Y + (int)MathF.Round(shape.FrameTop * bounds.Height), bottom = bounds.Bottom;
        int[] edges = shape.Leaves == 2 ? [left, (left + right) / 2, right] : [left, right];

        var leaves = new Texture2D[shape.Leaves];
        var spans = new (float Start, float End)[shape.Leaves];
        var hinges = new bool[shape.Leaves];
        for (int leaf = 0; leaf < leaves.Length; leaf++)
        {
            int width = edges[leaf + 1] - edges[leaf], height = bottom - top;
            var cut = new Color[width * height];
            for (int row = 0; row < height; row++)
                Array.Copy(pixels, (top + row) * size + edges[leaf], cut, row * width, width);
            leaves[leaf] = GameData.CreateMipped(device, width, height, cut);
            spans[leaf] = (edges[leaf] / (float)size, edges[leaf + 1] / (float)size);
            // A double door is hinged at its outer edges; a single one on the side its shape names.
            hinges[leaf] = shape.Leaves == 2 ? leaf == 0 : shape.Hinge == "left";
        }

        for (int row = top; row < bottom; row++)
            Array.Clear(pixels, row * size + left, right - left);
        return new DoorPieces(GameData.CreateMipped(device, size, size, pixels), leaves, new DoorLayout(spans, hinges, top / (float)size));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Frame.Dispose();
        foreach (Texture2D leaf in Leaves)
            leaf.Dispose();
    }
}
