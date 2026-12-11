// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>What a cell of the Dungeon Crawler Map Editor's grid looks like: a coloured tile with a symbol on it.</summary>
internal enum EditorTile
{
    /// <summary>Nothing: the cell keeps the grid's off-white.</summary>
    Empty,
    /// <summary>A stair up: light green with a dark green up arrow.</summary>
    StairsUp,
    /// <summary>A stair down: light green with a dark green down arrow.</summary>
    StairsDown,
    /// <summary>A light source: a torch on the wall of each side that has one (the legend shows one on the north).</summary>
    LightSource,
    /// <summary>A pit: pink, marked <c>^^^</c>.</summary>
    Pit,
    /// <summary>A chute: pink, marked <c>| |</c>.</summary>
    Chute,
    /// <summary>A rotator that turns clockwise: teal with a yellow clockwise arrow.</summary>
    RotatorClockwise,
    /// <summary>A rotator that turns counter-clockwise: teal with a yellow counter-clockwise arrow.</summary>
    RotatorCounterClockwise,
    /// <summary>Darkness: dark purple.</summary>
    Darkness,
    /// <summary>An inaccessible cell: solid black.</summary>
    Inaccessible,
    /// <summary>A key: light blue with a red key.</summary>
    Key,
    /// <summary>A chest: a tile of the floor's colour with a brown chest.</summary>
    Chest,
    /// <summary>A teleporter: bright green with a dark green double arrow.</summary>
    Teleporter,
    /// <summary>A combat: red with a black skull.</summary>
    Combat,
    /// <summary>A magic seal: dark blue with a white spiral.</summary>
    MagicSeal,
    /// <summary>A special event: brown with a white exclamation mark.</summary>
    SpecialEvent,
    /// <summary>A message on a cell with a wall: a wooden sign bolted to the wall.</summary>
    Message,
    /// <summary>A message on a cell with no wall: a signpost.</summary>
    MessagePost,
    /// <summary>A comment: off-white with a black C.</summary>
    Comment,
    /// <summary>The entrance, where the party starts: green with a white IN.</summary>
    Entrance,
    /// <summary>An exit to the town: green with a white OUT.</summary>
    Exit,
}

/// <summary>What decides a cell's look: its kind and what is noted on it.</summary>
/// <param name="Kind">The cell's kind.</param>
/// <param name="Rotator"><c>CW</c> or <c>CCW</c> on a turn table.</param>
/// <param name="Teleporter">Whether the cell is a teleporter's start or end.</param>
/// <param name="Combat">Whether the party meets an enemy here.</param>
/// <param name="Seal">Whether the cell has a magic seal.</param>
/// <param name="Event">Whether a special event happens here.</param>
/// <param name="Message">Whether the cell has a message.</param>
/// <param name="Comment">Whether the cell has a comment.</param>
/// <param name="MessageWall">The first side (north, east, south, west) with a wall, where a message's sign is bolted; none for a signpost.</param>
/// <param name="Torches">The sides with a torch on the wall, as letters of <c>NESW</c>; empty for none.</param>
/// <param name="Entrance">Whether the party starts here.</param>
internal readonly record struct CellLook(
    DungeonCell Kind, string? Rotator, bool Teleporter, bool Combat, bool Seal, bool Event, bool Message, bool Comment,
    Facing? MessageWall = null, string Torches = "", bool Entrance = false)
{
    /// <summary>Reads the look of a cell of a floor being edited.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The look.</returns>
    public static CellLook Of(FloorEditor editor, int x, int y)
    {
        CellMarks? marks = editor.MarksAt(x, y);
        DungeonCell kind = editor.CellAt(x, y);
        Facing? wall = null;
        if (marks?.Message is not null)
        {
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                if (editor.EdgeAt(x, y, side) == DungeonEdge.Wall)
                {
                    wall = side;
                    break;
                }
            }
        }

        return new CellLook(kind, marks?.Rotator, marks?.Partner is not null, marks?.Combat is not null,
            marks?.MagicSeal == true, marks?.SpecialEvent == true, marks?.Message is not null, marks?.Comment is not null, wall,
            marks?.Torches ?? "", (x, y) == (editor.Start.X, editor.Start.Y));
    }

    /// <summary>The look of a cell that shows one kind of tile, for the legend.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The look.</returns>
    public static CellLook ForTile(EditorTile tile)
    {
        var plain = new CellLook(DungeonCell.Floor, null, false, false, false, false, false, false);
        return tile switch
        {
            EditorTile.StairsUp => plain with { Kind = DungeonCell.UpStairs },
            EditorTile.StairsDown => plain with { Kind = DungeonCell.DownStairs },
            EditorTile.Pit => plain with { Kind = DungeonCell.Pit },
            EditorTile.Chute => plain with { Kind = DungeonCell.Shoot },
            EditorTile.RotatorClockwise => plain with { Kind = DungeonCell.TurnTable, Rotator = "CW" },
            EditorTile.RotatorCounterClockwise => plain with { Kind = DungeonCell.TurnTable, Rotator = "CCW" },
            EditorTile.Darkness => plain with { Kind = DungeonCell.DarkFloor },
            EditorTile.Inaccessible => plain with { Kind = DungeonCell.Rock },
            EditorTile.Key => plain with { Kind = DungeonCell.Key },
            EditorTile.Chest => plain with { Kind = DungeonCell.Chest },
            EditorTile.Teleporter => plain with { Teleporter = true },
            EditorTile.Combat => plain with { Combat = true },
            EditorTile.MagicSeal => plain with { Seal = true },
            EditorTile.SpecialEvent => plain with { Event = true },
            EditorTile.Message => plain with { Message = true, MessageWall = Facing.North },
            EditorTile.MessagePost => plain with { Message = true },
            EditorTile.Comment => plain with { Comment = true },
            EditorTile.LightSource => plain with { Torches = "N" },
            EditorTile.Entrance => plain with { Entrance = true },
            EditorTile.Exit => plain with { Kind = DungeonCell.Exit },
            _ => plain,
        };
    }

    /// <summary>
    /// Chooses what shows on the cell. The entrance is always the tile. Otherwise the cell's kind, when it has one (stairs,
    /// pit, chute, rotator, key, chest, exit, darkness or inaccessible), is the tile. On a plain floor the first of teleporter, combat, magic seal, special event,
    /// message and comment is the tile. Whatever else is noted shows as a small coloured chip along the cell's top edge,
    /// in that same order.
    /// </summary>
    /// <returns>The tile and the chips.</returns>
    public (EditorTile Tile, EditorTile[] Chips) Layers()
    {
        EditorTile kind = Kind switch
        {
            DungeonCell.UpStairs => EditorTile.StairsUp,
            DungeonCell.DownStairs => EditorTile.StairsDown,
            DungeonCell.Pit => EditorTile.Pit,
            DungeonCell.Shoot => EditorTile.Chute,
            DungeonCell.TurnTable => Rotator == "CCW" ? EditorTile.RotatorCounterClockwise : EditorTile.RotatorClockwise,
            DungeonCell.Key => EditorTile.Key,
            DungeonCell.Chest => EditorTile.Chest,
            DungeonCell.DarkFloor => EditorTile.Darkness,
            DungeonCell.Rock => EditorTile.Inaccessible,
            DungeonCell.Exit => EditorTile.Exit,
            _ => EditorTile.Empty,
        };
        var noted = new List<EditorTile>();
        if (Teleporter)
            noted.Add(EditorTile.Teleporter);
        if (Combat)
            noted.Add(EditorTile.Combat);
        if (Seal)
            noted.Add(EditorTile.MagicSeal);
        if (Event)
            noted.Add(EditorTile.SpecialEvent);
        if (Message)
            noted.Add(MessageWall is null ? EditorTile.MessagePost : EditorTile.Message);
        if (Comment)
            noted.Add(EditorTile.Comment);

        if (kind != EditorTile.Empty)
            noted.Insert(0, kind);
        if (Entrance)
            noted.Insert(0, EditorTile.Entrance);

        return noted.Count == 0 ? (EditorTile.Empty, []) : (noted[0], [.. noted.Skip(1)]);
    }
}

/// <summary>
/// Draws the Dungeon Crawler Map Editor's cells and edges from flat shapes: every colour, length and symbol is in
/// <see cref="MapEditorArtSettings"/> (AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json), and lengths are for a grid
/// <see cref="MapEditorArtSettings.ReferenceHeight"/> pixels high and grow with a taller one.
/// </summary>
internal sealed class MapEditorArt : IDisposable
{
    private readonly MapEditorArtSettings _art;
    private readonly UiFont _font;
    private readonly Texture2D _pixel;
    private float _scale = 1;

    /// <summary>Makes the pen.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="font">The font for the letters and marks on tiles; it must be set to draw to the window with no transform.</param>
    /// <param name="art">The settings.</param>
    public MapEditorArt(GraphicsDevice device, UiFont font, MapEditorArtSettings art)
    {
        _font = font;
        _art = art;
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>Sets the size lengths are drawn at.</summary>
    /// <param name="gridHeight">The grid's height in the window.</param>
    public void SetGridHeight(int gridHeight) => _scale = gridHeight / (float)_art.ReferenceHeight;

    /// <summary>The thickness of a line, in pixels.</summary>
    public int LineWidth => Math.Max(1, (int)MathF.Round(_art.LineWidth * _scale));

    /// <summary>Draws a filled rectangle.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The rectangle.</param>
    /// <param name="color">The colour.</param>
    public void Rect(SpriteBatch sprites, Rectangle area, Color color)
    {
        if (area.Width > 0 && area.Height > 0)
            sprites.Draw(_pixel, area, color);
    }

    /// <summary>Draws a straight line between two points.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="thickness">Its width, in pixels.</param>
    /// <param name="color">The colour.</param>
    private void Line(SpriteBatch sprites, Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 along = to - from;
        float length = along.Length();
        if (length > 0)
            sprites.Draw(_pixel, from, null, color, MathF.Atan2(along.Y, along.X), new Vector2(0, 0.5f),
                new Vector2(length, thickness), SpriteEffects.None, 0);
    }

    /// <summary>Fills a triangle with one-pixel rows, so its edges are the same at any angle.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="a">A corner.</param>
    /// <param name="b">A corner.</param>
    /// <param name="c">A corner.</param>
    /// <param name="color">The fill.</param>
    public void Triangle(SpriteBatch sprites, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        Vector2[] corners = [a, b, c];
        int top = (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
        int bottom = (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
        for (int y = top; y < bottom; y++)
        {
            float sample = y + 0.5f;
            float left = float.MaxValue, right = float.MinValue;
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = corners[i], q = corners[(i + 1) % 3];
                if (p.Y <= sample && q.Y > sample || q.Y <= sample && p.Y > sample)
                {
                    float x = p.X + (sample - p.Y) * (q.X - p.X) / (q.Y - p.Y);
                    left = MathF.Min(left, x);
                    right = MathF.Max(right, x);
                }
            }

            if (left <= right)
            {
                int from = (int)MathF.Round(left);
                Rect(sprites, new Rectangle(from, y, Math.Max(1, (int)MathF.Round(right) - from), 1), color);
            }
        }
    }

    /// <summary>Fills a disc, or a ring when a hole radius is given, with one-pixel rows.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="centre">The middle.</param>
    /// <param name="radius">The radius.</param>
    /// <param name="color">The colour.</param>
    /// <param name="hole">The radius of the hole, or 0 for none.</param>
    private void Disc(SpriteBatch sprites, Vector2 centre, float radius, Color color, float hole = 0)
    {
        for (int y = (int)MathF.Floor(centre.Y - radius); y < (int)MathF.Ceiling(centre.Y + radius); y++)
        {
            float dy = y + 0.5f - centre.Y;
            if (MathF.Abs(dy) > radius)
                continue;

            float outer = MathF.Sqrt(radius * radius - dy * dy);
            int left = (int)MathF.Round(centre.X - outer), right = (int)MathF.Round(centre.X + outer);
            if (MathF.Abs(dy) < hole)
            {
                float inner = MathF.Sqrt(hole * hole - dy * dy);
                int holeLeft = (int)MathF.Round(centre.X - inner), holeRight = (int)MathF.Round(centre.X + inner);
                Rect(sprites, new Rectangle(left, y, holeLeft - left, 1), color);
                Rect(sprites, new Rectangle(holeRight, y, right - holeRight, 1), color);
            }
            else
            {
                Rect(sprites, new Rectangle(left, y, right - left, 1), color);
            }
        }
    }

    /// <summary>Draws a wall or door. Connected doors have a line inside each square.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="start">The top left end of the edge.</param>
    /// <param name="horizontal">Whether the edge runs across the grid; otherwise it runs down it.</param>
    /// <param name="length">The edge's length in pixels.</param>
    /// <param name="edge">What the edge is.</param>
    /// <param name="hidden">Whether the door is hidden.</param>
    /// <param name="connected">Whether the edge borders a second square.</param>
    public void DrawEdge(SpriteBatch sprites, Point start, bool horizontal, int length, DungeonEdge edge, bool hidden, bool connected = false)
    {
        if (edge == DungeonEdge.Open)
            return;

        int width = LineWidth;
        Rectangle Piece(int from, int to, int offset = 0) => horizontal
            ? new Rectangle(start.X + from, start.Y + offset, to - from, width)
            : new Rectangle(start.X + offset, start.Y + from, width, to - from);

        if (edge == DungeonEdge.Wall)
        {
            Rect(sprites, Piece(0, length), _art.WallColor);
            return;
        }

        Color door = hidden ? _art.HiddenDoorColor : _art.DoorColor;
        int inset = (int)MathF.Round(length * _art.DoorWhiteFraction);
        int coloredEnd = length - inset;
        DrawDoorLine(0);
        const int seamGap = 1;
        int otherLine = -width - seamGap;
        if (connected)
            DrawDoorLine(otherLine);

        if (coloredEnd <= inset)
            return;

        // Two-way doors point into both squares. One-way doors point only in the permitted direction.
        bool pointsNegative = horizontal ? edge == DungeonEdge.OneWayNorth : edge == DungeonEdge.OneWayWest;
        if (edge == DungeonEdge.Door || !pointsNegative)
            DrawDoorTriangle(width, 1);
        if (edge == DungeonEdge.Door || pointsNegative)
            DrawDoorTriangle(connected ? otherLine : 0, -1);

        void DrawDoorLine(int offset)
        {
            Rect(sprites, Piece(0, inset, offset), _art.WallColor);
            Rect(sprites, Piece(inset, coloredEnd, offset), door);
            Rect(sprites, Piece(coloredEnd, length, offset), _art.WallColor);
        }

        void DrawDoorTriangle(int outerEdge, int direction)
        {
            float middle = (inset + coloredEnd) / 2f;
            Vector2 center = horizontal ? new(start.X + middle, start.Y + outerEdge) : new(start.X + outerEdge, start.Y + middle);
            Vector2 along = horizontal ? Vector2.UnitX : Vector2.UnitY;
            Vector2 normal = horizontal ? Vector2.UnitY : Vector2.UnitX;
            // Each end is one quarter of the colored segment away from its midpoint.
            Vector2 halfBase = along * ((coloredEnd - inset) / 4f);
            Vector2 tip = center + normal * (direction * Math.Max(1, _art.ArrowheadLength * _scale));
            Triangle(sprites, tip, center - halfBase, center + halfBase, door);
        }
    }

    /// <summary>Draws one kind of tile as a swatch, for the legend.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="swatch">The swatch's area.</param>
    /// <param name="tile">The tile.</param>
    public void DrawSwatchTile(SpriteBatch sprites, Rectangle swatch, EditorTile tile) => DrawCell(sprites, swatch, CellLook.ForTile(tile));

    /// <summary>Draws one kind of edge as a swatch, a short line across the middle of an area, for the legend.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="swatch">The swatch's area.</param>
    /// <param name="edge">The edge.</param>
    /// <param name="hidden">Whether it is a hidden door.</param>
    public void DrawSwatchEdge(SpriteBatch sprites, Rectangle swatch, DungeonEdge edge, bool hidden) =>
        DrawEdge(sprites, new Point(swatch.X, swatch.Center.Y - LineWidth / 2), true, swatch.Width, edge, hidden, connected: true);

    /// <summary>Draws a cell's tile and chips inside its area, leaving the grid line on its top and left.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="cell">The cell's area in the window.</param>
    /// <param name="look">What decides the look.</param>
    public void DrawCell(SpriteBatch sprites, Rectangle cell, CellLook look)
    {
        (EditorTile tile, EditorTile[] chips) = look.Layers();
        int line = LineWidth;
        var inner = new Rectangle(cell.X + line, cell.Y + line, cell.Width - line, cell.Height - line);
        if (tile is not (EditorTile.Empty or EditorTile.Message or EditorTile.MessagePost))
            Rect(sprites, inner, BackgroundOf(tile));

        DrawSymbol(sprites, inner, tile, look);
        foreach (Facing side in Enum.GetValues<Facing>())
        {
            if (look.Torches.Contains(FloorOptions.Letter(side)))
                DrawTorch(sprites, inner, side);
        }

        int chip = Math.Max(2, (int)(Math.Min(inner.Width, inner.Height) * _art.ChipFraction));
        for (int i = 0; i < chips.Length; i++)
            Rect(sprites, new Rectangle(inner.X + i * chip, inner.Y, chip, chip), BackgroundOf(chips[i]));
    }

    /// <summary>Gives the colour a cell of a kind is filled with.</summary>
    /// <param name="tile">The kind of cell.</param>
    /// <returns>The colour.</returns>
    private Color BackgroundOf(EditorTile tile) => tile switch
    {
        EditorTile.StairsUp or EditorTile.StairsDown => _art.StairsColor,
        EditorTile.Pit or EditorTile.Chute => _art.PitColor,
        EditorTile.RotatorClockwise or EditorTile.RotatorCounterClockwise => _art.RotatorColor,
        EditorTile.Darkness => _art.DarknessColor,
        EditorTile.Inaccessible => _art.InaccessibleColor,
        EditorTile.Key => _art.KeyColor,
        EditorTile.Chest => _art.ChestFloorColor,
        EditorTile.Teleporter => _art.TeleporterColor,
        EditorTile.Combat => _art.CombatColor,
        EditorTile.MagicSeal => _art.SealColor,
        EditorTile.SpecialEvent => _art.EventColor,
        EditorTile.Message or EditorTile.MessagePost or EditorTile.Comment => _art.NoteColor,
        EditorTile.Entrance or EditorTile.Exit => _art.GateColor,
        _ => Color.Black,
    };

    /// <summary>Writes a few letters in the middle of a cell, sized to it.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The letters.</param>
    /// <param name="area">Where, in window pixels.</param>
    /// <param name="color">The colour.</param>
    private void Text(SpriteBatch sprites, string text, Rectangle area, Color color) =>
        _font.DrawMiddle(sprites, text, area.Center.ToVector2(), Math.Min(area.Width, area.Height) * _art.SymbolTextFraction, color, area.Width);

    /// <summary>Draws the symbol of a kind of cell, such as the arrow of a stair or the skull of a combat.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">Where, in window pixels.</param>
    /// <param name="tile">The kind of cell.</param>
    /// <param name="look">How the cell is shown.</param>
    private void DrawSymbol(SpriteBatch sprites, Rectangle area, EditorTile tile, CellLook look)
    {
        float size = Math.Min(area.Width, area.Height);
        Vector2 c = area.Center.ToVector2();
        float stroke = MathF.Max(1, size / 9);
        switch (tile)
        {
            case EditorTile.StairsUp:
            case EditorTile.StairsDown:
                float way = tile == EditorTile.StairsUp ? -1 : 1;
                Line(sprites, c - new Vector2(0, way * size * 0.3f), c + new Vector2(0, way * size * 0.05f), stroke, _art.StairsArrowColor);
                Triangle(sprites, c + new Vector2(0, way * size * 0.34f), c + new Vector2(-size * 0.24f, way * -size * 0.04f),
                    c + new Vector2(size * 0.24f, way * -size * 0.04f), _art.StairsArrowColor);
                break;
            case EditorTile.Pit:
                DrawSpikes(sprites, c, size);
                break;
            case EditorTile.Chute:
                DrawSlide(sprites, c, size, stroke);
                break;
            case EditorTile.RotatorClockwise:
            case EditorTile.RotatorCounterClockwise:
                DrawRotator(sprites, c, size, stroke, tile == EditorTile.RotatorClockwise ? 1 : -1);
                break;
            case EditorTile.Key:
                DrawKey(sprites, c, size, stroke);
                break;
            case EditorTile.Chest:
                DrawChest(sprites, c, size, stroke);
                break;
            case EditorTile.Combat:
                DrawSkull(sprites, c, size);
                break;
            case EditorTile.Teleporter:
                Line(sprites, c - new Vector2(size * 0.3f, 0), c + new Vector2(size * 0.3f, 0), stroke, _art.TeleporterLineColor);
                Triangle(sprites, c + new Vector2(size * 0.42f, 0), c + new Vector2(size * 0.22f, -size * 0.17f),
                    c + new Vector2(size * 0.22f, size * 0.17f), _art.TeleporterLineColor);
                Triangle(sprites, c - new Vector2(size * 0.42f, 0), c - new Vector2(size * 0.22f, -size * 0.17f),
                    c - new Vector2(size * 0.22f, size * 0.17f), _art.TeleporterLineColor);
                break;
            case EditorTile.MagicSeal:
                DrawZigZag(sprites, c, size, MathF.Max(1, size / 12));
                break;
            case EditorTile.SpecialEvent:
                Text(sprites, _art.EventSymbol, area, _art.EventSymbolColor);
                break;
            case EditorTile.Message when look.MessageWall is { } wall:
                DrawWallSign(sprites, area, wall);
                break;
            case EditorTile.MessagePost:
                DrawSignpost(sprites, area);
                break;
            case EditorTile.Comment:
                Text(sprites, _art.CommentLetter, area, _art.LetterColor);
                break;
            case EditorTile.Entrance:
            case EditorTile.Exit:
                // A little in from the sides, so the wider word does not touch them.
                var word = area;
                word.Inflate(-(int)(size / 12), 0);
                Text(sprites, tile == EditorTile.Entrance ? _art.EntranceText : _art.ExitText, word, _art.GateTextColor);
                break;
        }
    }

    /// <summary>Draws a torch on the wall of a side: a stick standing out from the wall, with an iron ring and a flame (an orange teardrop with a yellow heart) at its end.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">Where, in window pixels.</param>
    /// <param name="side">The side whose wall the torch is on.</param>
    private void DrawTorch(SpriteBatch sprites, Rectangle area, Facing side)
    {
        float size = Math.Min(area.Width, area.Height);
        float stick = Math.Max(1, size / 12), reach = size * 0.3f;
        Vector2 c = area.Center.ToVector2();
        // Unit vectors: out from the wall into the cell, and along the wall.
        Vector2 inward = side switch
        {
            Facing.North => new Vector2(0, 1),
            Facing.South => new Vector2(0, -1),
            Facing.West => new Vector2(1, 0),
            _ => new Vector2(-1, 0),
        };
        Vector2 wall = side switch
        {
            Facing.North => new Vector2(c.X, area.Y),
            Facing.South => new Vector2(c.X, area.Bottom),
            Facing.West => new Vector2(area.X, c.Y),
            _ => new Vector2(area.Right, c.Y),
        };
        Vector2 tip = wall + inward * reach;
        Line(sprites, wall, tip, stick, _art.TorchStickColor);
        Vector2 across = new(-inward.Y, inward.X);
        Triangle(sprites, tip + inward * size * 0.26f, tip - across * size * 0.13f, tip + across * size * 0.13f, _art.TorchFlameColor);
        Triangle(sprites, tip + inward * size * 0.14f, tip - across * size * 0.06f, tip + across * size * 0.06f, Color.Lerp(_art.TorchFlameColor, Color.Yellow, 0.7f));
    }

    /// <summary>Draws a wooden sign bolted to a wall: a board flush against the wall's side of the cell.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">Where, in window pixels.</param>
    /// <param name="side">The side whose wall the sign is on.</param>
    private void DrawWallSign(SpriteBatch sprites, Rectangle area, Facing side)
    {
        float size = Math.Min(area.Width, area.Height);
        int along = Math.Max(6, (int)(size * 0.6f)), depth = Math.Max(5, (int)(size * 0.4f));
        int across = (int)(area.Center.X - along / 2f), down = (int)(area.Center.Y - along / 2f);
        DrawBoard(sprites, side switch
        {
            Facing.North => new Rectangle(across, area.Y, along, depth),
            Facing.South => new Rectangle(across, area.Bottom - depth, along, depth),
            Facing.West => new Rectangle(area.X, down, depth, along),
            _ => new Rectangle(area.Right - depth, down, depth, along),
        });
    }

    /// <summary>Draws a signpost: a post with a sign on top.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">Where, in window pixels.</param>
    private void DrawSignpost(SpriteBatch sprites, Rectangle area)
    {
        float size = Math.Min(area.Width, area.Height);
        int post = Math.Max(1, (int)(size / 9));
        int top = area.Y + (int)(size * 0.3f);
        Rect(sprites, new Rectangle((int)(area.Center.X - post / 2f), top, post, area.Bottom - top - 1), _art.PostColor);
        int wide = Math.Max(6, (int)(size * 0.7f)), high = Math.Max(5, (int)(size * 0.38f));
        DrawBoard(sprites, new Rectangle((int)(area.Center.X - wide / 2f), area.Y + (int)(size * 0.06f), wide, high));
    }

    /// <summary>Draws a wooden board with a dark edge, two lines of writing and a bolt at each end.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="board">The board's area, in window pixels.</param>
    private void DrawBoard(SpriteBatch sprites, Rectangle board)
    {
        Rect(sprites, board, _art.SignBorderColor);
        var face = new Rectangle(board.X + 1, board.Y + 1, Math.Max(1, board.Width - 2), Math.Max(1, board.Height - 2));
        Rect(sprites, face, _art.SignColor);
        if (face.Width >= face.Height)
        {
            Rect(sprites, new Rectangle(face.X + 2, face.Y + (int)(face.Height * 0.25f), Math.Max(1, face.Width - 4), 1), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X + 2, face.Y + (int)(face.Height * 0.6f), Math.Max(1, (face.Width - 4) * 2 / 3), 1), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X, face.Center.Y, 1, 1), _art.SignBoltColor);
            Rect(sprites, new Rectangle(face.Right - 1, face.Center.Y, 1, 1), _art.SignBoltColor);
        }
        else
        {
            Rect(sprites, new Rectangle(face.X + (int)(face.Width * 0.25f), face.Y + 2, 1, Math.Max(1, face.Height - 4)), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.X + (int)(face.Width * 0.6f), face.Y + 2, 1, Math.Max(1, (face.Height - 4) * 2 / 3)), _art.SignWritingColor);
            Rect(sprites, new Rectangle(face.Center.X, face.Y, 1, 1), _art.SignBoltColor);
            Rect(sprites, new Rectangle(face.Center.X, face.Bottom - 1, 1, 1), _art.SignBoltColor);
        }
    }

    /// <summary>Draws the line from a teleporter to the other end of its link.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="from">The middle of the selected cell.</param>
    /// <param name="to">The middle of the cell at the other end.</param>
    public void DrawLink(SpriteBatch sprites, Vector2 from, Vector2 to) =>
        Line(sprites, from, to, MathF.Max(1, MathF.Round(_art.LinkWidth * _scale)), _art.TeleporterLineColor);

    /// <summary>Draws an arc of about three quarters of a circle with an arrowhead where it ends.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    /// <param name="stroke">The width of a line, in pixels.</param>
    /// <param name="turn">1 for clockwise, -1 for counterclockwise.</param>
    private void DrawRotator(SpriteBatch sprites, Vector2 c, float size, float stroke, int turn)
    {
        float radius = size * 0.27f;
        const int steps = 18;
        float start = MathHelper.ToRadians(-110), sweep = MathHelper.ToRadians(250) * turn;
        Vector2 previous = c + radius * new Vector2(MathF.Cos(start), MathF.Sin(start));
        for (int i = 1; i <= steps; i++)
        {
            float angle = start + sweep * i / steps;
            Vector2 next = c + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            Line(sprites, previous, next, stroke, _art.RotatorSymbolColor);
            previous = next;
        }

        float end = start + sweep;
        Vector2 tangent = turn * new Vector2(-MathF.Sin(end), MathF.Cos(end));
        var across = new Vector2(-tangent.Y, tangent.X);
        Vector2 tip = previous + tangent * size * 0.2f;
        Vector2 back = previous - tangent * size * 0.03f;
        Triangle(sprites, tip, back + across * size * 0.17f, back - across * size * 0.17f, _art.RotatorSymbolColor);
    }

    /// <summary>Draws a key lying on its side: a ring at the left, a shaft and two teeth.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    /// <param name="stroke">The width of a line, in pixels.</param>
    private void DrawKey(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        Vector2 ring = c + new Vector2(-size * 0.2f, 0);
        Disc(sprites, ring, size * 0.17f, _art.KeyIconColor, size * 0.17f - stroke);
        float shaftEnd = c.X + size * 0.33f;
        Rect(sprites, new Rectangle((int)(ring.X + size * 0.17f), (int)(c.Y - stroke / 2), (int)(shaftEnd - ring.X - size * 0.17f), (int)MathF.Ceiling(stroke)), _art.KeyIconColor);
        Rect(sprites, new Rectangle((int)(shaftEnd - stroke), (int)c.Y, (int)MathF.Ceiling(stroke), (int)(size * 0.2f)), _art.KeyIconColor);
        Rect(sprites, new Rectangle((int)(shaftEnd - stroke * 3), (int)c.Y, (int)MathF.Ceiling(stroke), (int)(size * 0.14f)), _art.KeyIconColor);
    }

    /// <summary>Draws a skull: a round head with two eye holes, and a jaw with a gap between its teeth.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    private void DrawSkull(SpriteBatch sprites, Vector2 c, float size)
    {
        Color hole = _art.CombatColor;
        Disc(sprites, c + new Vector2(0, -size * 0.07f), size * 0.27f, _art.SkullColor);
        Rect(sprites, new Rectangle((int)(c.X - size * 0.15f), (int)(c.Y + size * 0.1f), (int)(size * 0.3f), (int)(size * 0.2f)), _art.SkullColor);
        Disc(sprites, c + new Vector2(-size * 0.1f, -size * 0.08f), size * 0.07f, hole);
        Disc(sprites, c + new Vector2(size * 0.1f, -size * 0.08f), size * 0.07f, hole);
        Rect(sprites, new Rectangle((int)(c.X - 0.5f), (int)(c.Y + size * 0.18f), 1, (int)(size * 0.12f)), hole);
    }

    /// <summary>Draws a horizontal zig-zag line across the middle: six strokes, up and down.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    /// <param name="stroke">The width of a line, in pixels.</param>
    private void DrawZigZag(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        const int strokes = 6;
        float width = size * 0.72f, height = size * 0.18f;
        Vector2 previous = new(c.X - width / 2, c.Y + height);
        for (int i = 1; i <= strokes; i++)
        {
            Vector2 next = new(c.X - width / 2 + width * i / strokes, c.Y + (i % 2 == 0 ? height : -height));
            Line(sprites, previous, next, stroke, _art.SealLineColor);
            previous = next;
        }
    }

    /// <summary>Draws spikes: a row of three upright triangles on a base line.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    private void DrawSpikes(SpriteBatch sprites, Vector2 c, float size)
    {
        float width = size * 0.72f / 3, baseY = c.Y + size * 0.26f, top = c.Y - size * 0.26f;
        for (int i = 0; i < 3; i++)
        {
            float left = c.X - size * 0.36f + i * width;
            Triangle(sprites, new Vector2(left + width / 2, top), new Vector2(left + width, baseY), new Vector2(left, baseY), _art.PitSymbolColor);
        }
    }

    /// <summary>Draws a slide: a ramp running down to the right with a support under its high end and a rail along it.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    /// <param name="stroke">The width of a line, in pixels.</param>
    private void DrawSlide(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        Vector2 high = c + new Vector2(-size * 0.3f, -size * 0.22f), low = c + new Vector2(size * 0.3f, size * 0.24f);
        Line(sprites, high, low, stroke * 1.6f, _art.PitSymbolColor);
        Line(sprites, high, new Vector2(high.X, c.Y + size * 0.3f), stroke, _art.PitSymbolColor);
        Line(sprites, high - new Vector2(0, size * 0.08f), low - new Vector2(0, size * 0.08f), MathF.Max(1, stroke / 2), _art.PitSymbolColor);
    }

    /// <summary>Draws a chest: a body with a rounded lid, a band along the seam and a clasp.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="c">The middle of the cell.</param>
    /// <param name="size">The cell's size, in pixels.</param>
    /// <param name="stroke">The width of a line, in pixels.</param>
    private void DrawChest(SpriteBatch sprites, Vector2 c, float size, float stroke)
    {
        var body = new Rectangle((int)(c.X - size * 0.34f), (int)(c.Y - size * 0.04f), (int)(size * 0.68f), (int)(size * 0.32f));
        var lid = new Rectangle(body.X, (int)(c.Y - size * 0.28f), body.Width, (int)(size * 0.26f));
        Rect(sprites, body, _art.ChestIconColor);
        Rect(sprites, lid, _art.ChestIconColor);
        Rect(sprites, new Rectangle(body.X, lid.Bottom - 1, body.Width, Math.Max(1, (int)(stroke / 2))), _art.ChestTrimIconColor);
        Rect(sprites, new Rectangle((int)(c.X - size * 0.05f), (int)(c.Y - size * 0.08f), Math.Max(2, (int)(size * 0.1f)), (int)(size * 0.14f)), _art.ChestTrimIconColor);
    }

    /// <inheritdoc/>
    public void Dispose() => _pixel.Dispose();
}
