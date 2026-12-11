// 261211_code
// 261211_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>What a piece of the dungeon view shows.</summary>
internal enum DungeonFaceKind
{
    /// <summary>The darkness beyond the furthest cells drawn.</summary>
    Far,
    /// <summary>The ceiling of one cell.</summary>
    Ceiling,
    /// <summary>The floor of one cell.</summary>
    Floor,
    /// <summary>The face of a wall that looks straight at the party.</summary>
    Front,
    /// <summary>The side of a wall, running away from the party.</summary>
    Side,
    /// <summary>A door, of any kind, that looks straight at the party.</summary>
    Door,
    /// <summary>A door, of any kind, in a wall that runs away from the party.</summary>
    SideDoor,
    /// <summary>The frame of a door that is swinging open, wall-sized and clear where the leaves are.</summary>
    DoorFrame,
    /// <summary>A leaf of a door that is swinging open.</summary>
    DoorLeaf,
    /// <summary>A message's board that looks straight at the party, on a wall ahead or on a signpost, painted with its text.</summary>
    SignBoard,
    /// <summary>A message's board on a wall that runs away from the party, painted with its text.</summary>
    SignBoardSide,
    /// <summary>The post of a signpost.</summary>
    Post,
    /// <summary>A key lying on the floor of a cell, flat in the middle of it.</summary>
    Key,
    /// <summary>A chest standing on the floor of a cell: the body.</summary>
    Chest,
    /// <summary>The lid and clasp of a chest, a lighter slab on top of its body.</summary>
    ChestTrim,
    /// <summary>A torch on a wall that looks straight at the party, painted by <see cref="TorchArt"/> with clear corners.</summary>
    Torch,
    /// <summary>A torch on a wall that runs away from the party.</summary>
    TorchSide,
    /// <summary>The warm light of a torch on the wall round it, drawn by adding to what is there, behind the torch.</summary>
    Glow,
    /// <summary>The light of a torch on a wall that runs away from the party.</summary>
    GlowSide,
    /// <summary>A curved segment of the exit sign with its lettering.</summary>
    ExitCylinder,
    /// <summary>The glowing underside of the cylinder.</summary>
    ExitCap,
    /// <summary>A piece of a chain link hanging from the ceiling.</summary>
    ExitChain,
    /// <summary>The glow around a lit exit sign, added over what is behind it.</summary>
    ExitGlow,
    /// <summary>A small red reflection on a wall at the height of the exit lamp.</summary>
    ExitWallGlow,
    /// <summary>A small red reflection on the ceiling over the exit lamp.</summary>
    ExitCeilingGlow,
}

/// <summary>One four-cornered piece of the dungeon view, in screen pixels.</summary>
/// <param name="Kind">What it shows.</param>
/// <param name="Corners">Its corners in order round its edge.</param>
/// <param name="Fog">How far it has faded into the distance, from 0 (near) to 1 (as far as the view goes).</param>
/// <param name="StartU">The horizontal fraction of a face removed by the near clip plane.</param>
/// <param name="Sign">For a message's board, the cell whose message it shows.</param>
/// <param name="HeightCells">How tall the face is in cells, 1 for a whole wall; a board is shorter.</param>
/// <param name="Light">How brightly the torches light the face, from 0 to 1 (<see cref="DungeonFloor.LightAt"/>); for a torch or its glow, the cell it is in is in <paramref name="Sign"/>.</param>
/// <param name="Dark"><see langword="true"/> for a face in a Darkness cell: it is black except where torchlight reaches it.</param>
/// <param name="DoorStyle">The appearance of a door face.</param>
/// <param name="DoorFace">The decorated face of a door, when it has writing.</param>
/// <param name="ExitSurface">Exact 3D depths and texture coordinates for the hanging sign, when present.</param>
/// <param name="WallStyle">The texture index of the shared wall edge.</param>
/// <param name="FloorStyle">For a floor, the index of its dirt texture, or -1 for a flat colour.</param>
/// <param name="SurfaceDepths">For a floor or ceiling, the distances of its far and near edges.</param>
/// <param name="TorchSeed">For a torch or its glow, which torch it is (<see cref="DungeonFloor.TorchSeed"/>), so each flickers on its own.</param>
/// <param name="Uv">The part of its picture the face shows, as left, top, right and bottom from 0 to 1, or <see langword="null"/> for all of it.</param>
/// <param name="Leaf">For a leaf of a swinging door, which leaf it is, from the left as seen.</param>
/// <param name="CeilingTexture">The asset name of a ceiling texture, when assigned.</param>
internal readonly record struct DungeonFace(
    DungeonFaceKind Kind, Vector2[] Corners, float Fog, float StartU = 0, (int X, int Y)? Sign = null, float HeightCells = 1, float Light = 0,
    bool Dark = false, DungeonDoorStyle DoorStyle = DungeonDoorStyle.Arched,
    ExitSignSurface? ExitSurface = null, int WallStyle = 0, int FloorStyle = -1, Vector2 SurfaceDepths = default, string? CeilingTexture = null, DungeonEdgeMark? DoorFace = null, int TorchSeed = 0,
    Vector4? Uv = null, int Leaf = 0);

/// <summary>A door that is open, or swinging open, in the view.</summary>
/// <param name="Face">The door as seen from the square the party stands in: that square and the side of it the door is on.</param>
/// <param name="Layout">Where the door's leaves stand.</param>
/// <param name="Angle">How far open it is, in radians.</param>
/// <param name="Swing">Whether it swings away from the party or toward it.</param>
internal sealed record DoorOpening(DungeonEdgeMark Face, DoorLayout Layout, float Angle, DoorSwing Swing);

/// <summary>
/// Where a wall face stands in the view: along it, a distance of 1 from its start is the width of a cell, and a door
/// swinging toward the party turns toward the wall's party side.
/// </summary>
/// <param name="X">The wall's start across the view, to the right being positive.</param>
/// <param name="Z">The wall's start away from the party.</param>
/// <param name="AlongX">How far across the view a step of 1 along the wall goes.</param>
/// <param name="AlongZ">How far away from the party a step of 1 along the wall goes.</param>
/// <param name="TowardX">The way across the view that is toward the party's side of the wall.</param>
/// <param name="TowardZ">The way away from the party that is toward the party's side of the wall.</param>
internal readonly record struct WallFrame(float X, float Z, float AlongX, float AlongZ, float TowardX, float TowardZ);

/// <summary>
/// Works out the first-person view of a dungeon floor: the walls, doors, floor and ceiling the party sees, as flat
/// pieces in perspective, listed from the furthest to the nearest so that drawing them in order hides what is behind.
/// The party stands near the back of its own cell: a cell <c>a</c> steps ahead runs from distance
/// <c>a - 1 + near</c> to <c>a + near</c>, and a cell at distance <c>near</c> fills the view's height.
/// </summary>
internal static class DungeonViewGeometry
{
    /// <summary>Nothing nearer than this distance is drawn, so the walls beside the party stay finite.</summary>
    private const float ClipDistance = 0.05f;

    /// <summary>A door leaf swinging toward the party stops this far from them, in cells.</summary>
    private const float OpenLeafClip = 0.2f;

    /// <summary>A key on the floor is this wide, as a part of a cell, and twice this long.</summary>
    private const float KeySize = 0.12f;

    /// <summary>A chest on the floor is this wide and this deep, as parts of a cell.</summary>
    private const float ChestWidth = 0.4f, ChestDepth = 0.3f;

    /// <summary>A signpost nearer than this is not drawn, since it would be on top of the party.</summary>
    private const float PostClipDistance = 0.3f;

    /// <summary>Half the width of a torch's picture, in cells; the picture is twice as tall as wide.</summary>
    private const float TorchHalfWidth = 0.14f;

    /// <summary>The top and bottom of a torch's picture on a wall, in cells from the wall's middle, down being positive.</summary>
    private const float TorchTop = -0.42f, TorchBottom = 0.14f;

    /// <summary>How far along a wall a torch moves aside when the cell's sign is on the same wall, in cells.</summary>
    private const float TorchBesideSign = 0.5f - TorchHalfWidth;

    /// <summary>How far out from a side wall the middle of its torch stands, in cells.</summary>
    private const float SideTorchOut = 0.07f;

    /// <summary>
    /// How much of a side wall's torch is turned toward the party: the sine and cosine of the angle its picture makes with the
    /// wall. Flat on the wall it would be seen edge on, as a thin stick.
    /// </summary>
    private const float SideTorchSine = 0.866f, SideTorchCosine = 0.5f;

    /// <summary>The gap left between a sign and a torch on the same wall, and between the sign and the wall's far end.</summary>
    private const float SignGap = 0.02f;

    /// <summary>
    /// Where a sign goes on a wall: how far along it from the middle its centre is, and how much it is shrunk. A sign sharing
    /// its wall with a torch moves, and if it must shrinks, so the torch is beside it and not in front of its words.
    /// </summary>
    /// <param name="sign">The sign.</param>
    /// <param name="besideTorch">Whether the wall also has a torch.</param>
    /// <returns>The centre, to the left as read being negative, and the scale of the sign's width and height.</returns>
    internal static (float Centre, float Scale) SignPlace(DungeonSign sign, bool besideTorch)
    {
        if (!besideTorch)
            return (0, 1);

        const float left = -0.5f + SignGap, right = TorchBesideSign - TorchHalfWidth - SignGap;
        float scale = Math.Min(1, (right - left) / (2 * sign.HalfWidth));
        return (Math.Min(0, right - scale * sign.HalfWidth), scale);
    }


    /// <summary>Lists the pieces of the view, furthest first.</summary>
    /// <param name="floor">The floor.</param>
    /// <param name="position">Where the party stands and faces.</param>
    /// <param name="view">The view's area on the screen.</param>
    /// <param name="depth">How many cells ahead are drawn.</param>
    /// <param name="near">The distance at which a cell fills the view's height; see the class summary.</param>
    /// <param name="taken">The cells of the keys the party has picked up, which no longer lie on the floor, or <see langword="null"/> for none.</param>
    /// <param name="exitLightRadius">The distance the exit sign's light reaches, in cells.</param>
    /// <param name="exitSwing">The current pendulum angle in radians of the signs that swing.</param>
    /// <param name="exitSpin">How far the signs' lettering has turned, in radians.</param>
    /// <param name="unlitGlow">How bright a sign that is not lit is drawn.</param>
    /// <param name="openings">The doors that are open or swinging open, by the face they are seen by, drawn in pieces, or <see langword="null"/> for none.</param>
    /// <param name="forward">How far ahead of its usual place in the party's square the viewpoint is, in cells, for smooth movement; it should stay inside the square.</param>
    /// <param name="lateral">How far to the right of the square's middle the viewpoint is, in cells, from -0.5 to 0.5.</param>
    /// <returns>The pieces, to be drawn in order.</returns>
    public static List<DungeonFace> Build(DungeonFloor floor, DungeonPosition position, Rectangle view, int depth, float near, IReadOnlySet<DungeonPoint>? taken = null,
        float exitLightRadius = 2, float exitSwing = 0, float exitSpin = 0, float unlitGlow = 1, IReadOnlyDictionary<DungeonEdgeMark, DoorOpening>? openings = null,
        float forward = 0, float lateral = 0)
    {
        var faces = new List<DungeonFace>();
        Vector2 centre = view.Center.ToVector2();
        float focal = view.Height * near;
        Vector2 Project(float x, float y, float z) => centre + new Vector2(x - lateral, y) * (focal / z);
        // Fog is measured from the real near distance; the cells' distances below move with the viewpoint.
        float fogStart = near;
        float Fog(float z) => Math.Clamp((z - fogStart) / depth, 0, 1);
        near -= forward;

        (int originX, int originY) = position.Relative(0, 0);
        (int rightX, int rightY) = position.Relative(0, 1);
        (int forwardX, int forwardY) = position.Relative(1, 0);

        // Points sit just inside the face's own cell so opposite sides of a wall receive separate light.
        float ExitLight(int x, int y, float right, float forward) => floor.ExitLightAt(
            x + 0.5f + right * (rightX - originX) + forward * (forwardX - originX),
            y + 0.5f + right * (rightY - originY) + forward * (forwardY - originY), exitLightRadius);

        float exitYaw = -(int)position.Facing * MathHelper.PiOver2;

        // The far darkness, then the floor and ceiling of each cell from the far end towards the party.
        float far = depth + near;
        int reach = (int)MathF.Ceiling(view.Width / 2f / focal * far + 0.5f + MathF.Abs(lateral));
        faces.Add(Quad(DungeonFaceKind.Far, 1,
            new(view.Left, Project(0, -0.5f, far).Y), new(view.Right, Project(0, -0.5f, far).Y),
            new(view.Right, Project(0, 0.5f, far).Y), new(view.Left, Project(0, 0.5f, far).Y)));
        for (int ahead = depth; ahead >= 0; ahead--)
        {
            float back = ahead + near, front = Math.Max(ClipDistance, ahead - 1 + near);
            // A row wholly behind the viewpoint is not drawn.
            if (back <= ClipDistance)
                continue;
            float fog = Fog((back + front) / 2);
            for (int right = -reach; right <= reach; right++)
            {
                float left = right - 0.5f, across = right + 0.5f;
                // A cell wholly off to one side of the view is left out.
                if (Project(left, 0, back).X > view.Right || Project(across, 0, back).X < view.Left)
                    continue;

                (int x, int y) = position.Relative(ahead, right);
                float light = floor.LightAt(x + 0.5f, y + 0.5f);
                bool dark = floor.IsDark(x, y);
                FloorTile? ceiling = floor.CeilingAt(x, y);
                faces.Add(Quad(DungeonFaceKind.Ceiling, fog, Project(left, -0.5f, front), Project(across, -0.5f, front),
                    Project(across, -0.5f, back), Project(left, -0.5f, back), light: light, dark: dark) with
                    { CeilingTexture = ceiling is { Style: >= 0 } ? ceiling.Texture : null, SurfaceDepths = new Vector2(back, front) });
                AddExitReflection(x, y, right, back - 0.5f, Vector2.Zero);
                // An exit sign's light does not reach the floor.
                faces.Add(Quad(DungeonFaceKind.Floor, fog, Project(left, 0.5f, back), Project(across, 0.5f, back),
                    Project(across, 0.5f, front), Project(left, 0.5f, front), light: light, dark: dark) with
                    { FloorStyle = floor.FloorStyleAt(x, y), SurfaceDepths = new Vector2(back, front) });
                if (floor.CellAt(x, y) == DungeonCell.Chest)
                {
                    // The chest: a wide slab in the middle of the cell, with a narrower, lighter slab along its middle for the lid's clasp.
                    float centreAhead = ahead - 0.5f + near;
                    float bodyNear = Math.Max(ClipDistance, centreAhead - ChestDepth / 2), bodyFar = centreAhead + ChestDepth / 2;
                    faces.Add(Quad(DungeonFaceKind.Chest, fog, Project(right - ChestWidth / 2, 0.5f, bodyFar), Project(right + ChestWidth / 2, 0.5f, bodyFar),
                        Project(right + ChestWidth / 2, 0.5f, bodyNear), Project(right - ChestWidth / 2, 0.5f, bodyNear), light: light, dark: dark));
                    faces.Add(Quad(DungeonFaceKind.ChestTrim, fog, Project(right - ChestWidth / 2, 0.5f, centreAhead + ChestDepth / 6), Project(right + ChestWidth / 2, 0.5f, centreAhead + ChestDepth / 6),
                        Project(right + ChestWidth / 2, 0.5f, Math.Max(ClipDistance, centreAhead - ChestDepth / 6)), Project(right - ChestWidth / 2, 0.5f, Math.Max(ClipDistance, centreAhead - ChestDepth / 6)), light: light, dark: dark));
                }

                if (floor.CellAt(x, y) == DungeonCell.Key && taken?.Contains(new DungeonPoint(x, y)) != true)
                {
                    // The key: a small slab on the floor, in the middle of the cell.
                    float middle = right, nearEdge = Math.Max(ClipDistance, ahead - 0.5f - KeySize + near), farEdge = ahead - 0.5f + KeySize + near;
                    faces.Add(Quad(DungeonFaceKind.Key, fog, Project(middle - KeySize / 2, 0.5f, farEdge), Project(middle + KeySize / 2, 0.5f, farEdge),
                        Project(middle + KeySize / 2, 0.5f, nearEdge), Project(middle - KeySize / 2, 0.5f, nearEdge), light: light, dark: dark));
                }
            }
        }

        // Walls and doors stand on the edges between cells, far rows first. In a row the sides come first, the outer
        // ones before the inner, so the inner cover them; then the faces that look straight at the party.
        Facing toLeft = Facings.Turned(position.Facing, 3), toRight = Facings.Turned(position.Facing, 1);
        for (int ahead = depth; ahead >= 0; ahead--)
        {
            float back = ahead + near, front = ahead - 1 + near;
            float sideNear = Math.Max(ClipDistance, front);
            for (int outward = reach; outward >= 0; outward--)
            {
                AddExit(-outward - 1);
                AddExit(outward + 1);
                AddSide(-outward);
                AddSide(outward + 1);
            }
            AddExit(0);

            if (front <= ClipDistance)
                continue;
            for (int right = -reach; right <= reach; right++)
            {
                (int x, int y) = position.Relative(ahead - 1, right);
                if (floor.CellAt(x, y) == DungeonCell.Rock || floor.EdgeToward(x, y, position.Facing) is var edge && edge == DungeonEdge.Open)
                    continue;

                DungeonFace wall = Quad(DungeonFaceKind.Front, Fog(front),
                    Project(right - 0.5f, -0.5f, front), Project(right + 0.5f, -0.5f, front),
                    Project(right + 0.5f, 0.5f, front), Project(right - 0.5f, 0.5f, front), light: WallLight(floor, x, y, position.Facing), dark: floor.IsDark(x, y));
                wall = wall with { WallStyle = floor.WallStyleAt(x, y, position.Facing) };
                var doorMark = new DungeonEdgeMark(x, y, position.Facing);
                DoorOpening? open = null;
                bool swinging = edge == DungeonEdge.Door && openings is not null && openings.TryGetValue(doorMark, out open);
                if (swinging)
                    AddSwingingDoor(wall, open!, doorMark, new WallFrame(right - 0.5f, front, 1, 0, 0, -1));
                else
                    faces.Add(wall);
                // A door stands in the wall: its doorway is drawn over the stone.
                if (edge != DungeonEdge.Wall)
                {
                    var face = doorMark;
                    DoorDetails? details = floor.DetailsAt(face);
                    if (!swinging)
                        faces.Add(wall with { Kind = DungeonFaceKind.Door, DoorStyle = floor.DoorStyleAt(x, y, position.Facing), DoorFace = face });
                    if (details is not null)
                        AddDoorTorches(details, DungeonFaceKind.Torch, (x, y), position.Facing, Fog(front), (u, v) => Project(right + u, v, front));
                }
                AddExitReflection(x, y, right, front - 0.5f, Vector2.UnitY);
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == position.Facing)
                    AddBoard(DungeonFaceKind.SignBoard, floor, (x, y), Fog(front), (u, v) => Project(right + u, v, front),
                        floor.HasTorch(x, y, position.Facing));
                if (edge == DungeonEdge.Wall && floor.HasTorch(x, y, position.Facing))
                {
                    // A torch beside a sign on the same wall, not in front of it.
                    float shift = floor.MessageWall(x, y) == position.Facing ? TorchBesideSign : 0;
                    faces.Add(Quad(DungeonFaceKind.Glow, Fog(front), Project(right - 0.5f, -0.5f, front), Project(right + 0.5f, -0.5f, front),
                        Project(right + 0.5f, 0.5f, front), Project(right - 0.5f, 0.5f, front), 0, (x, y),
                        torchSeed: DungeonFloor.TorchSeed(x, y, position.Facing, 0)));
                    AddTorch(DungeonFaceKind.Torch, (x, y), position.Facing, Fog(front), (u, v) => Project(right + shift + u, v, front));
                }
            }

            // A message in a cell with no wall stands on a signpost in the middle of the cell, facing the party.
            for (int right = -reach; right <= reach && front > ClipDistance; right++)
            {
                (int x, int y) = position.Relative(ahead - 1, right);
                float post = front - 0.5f;
                if (floor.CellAt(x, y) == DungeonCell.Rock || floor.MessageAt(x, y) is null || floor.MessageWall(x, y) is not null
                    || post < PostClipDistance)
                    continue;

                float fog = Fog(post);
                float boardBottom = DungeonSign.Of(floor.MessageAt(x, y)!).Bottom;
                bool dark = floor.IsDark(x, y);
                faces.Add(Quad(DungeonFaceKind.Post, fog, Project(right - 0.04f, boardBottom, post), Project(right + 0.04f, boardBottom, post),
                    Project(right + 0.04f, 0.5f, post), Project(right - 0.04f, 0.5f, post),
                    light: dark ? floor.LightAt(x + 0.5f, y + 0.5f) : 0, dark: dark));
                AddBoard(DungeonFaceKind.SignBoard, floor, (x, y), fog, (u, v) => Project(right + u, v, post));
            }

            // A door open or swinging open: the stone round its doorway, its frame, and each leaf turned about its hinge. A leaf
            // that swings away is behind the wall, so it is drawn first and the wall hides what is not in the doorway; one that
            // swings toward the party is in front of it, and is drawn last.
            void AddSwingingDoor(DungeonFace wall, DoorOpening open, DungeonEdgeMark mark, WallFrame frame)
            {
                DoorLayout pieces = open.Layout;
                bool away = open.Swing == DoorSwing.Away;
                // The way a leaf turns, in the view: away from the party's side of the wall, or toward it.
                (float turnX, float turnZ) = away ? (-frame.TowardX, -frame.TowardZ) : (frame.TowardX, frame.TowardZ);
                (float, float, float) At(float along, float turned, float down) =>
                    (frame.X + frame.AlongX * along + turnX * turned, down, Math.Max(ClipDistance, frame.Z + frame.AlongZ * along + turnZ * turned));
                Vector2 Corner(float u, float v) { (float x, float y, float z) = At(u, 0, -0.5f + v); return Project(x, y, z); }
                var leaves = new List<DungeonFace>();
                var leafDepths = new List<float>();
                for (int leaf = 0; leaf < pieces.Spans.Length; leaf++)
                {
                    (float start, float end) = pieces.Spans[leaf];
                    bool hingeAtStart = pieces.HingeAtStart[leaf];
                    float length = end - start;
                    // Toward the party a leaf stops short of passing through the party's eye.
                    float sine = MathF.Sin(open.Angle);
                    if (turnZ < 0)
                        sine = Math.Min(sine, Math.Max(0, (frame.Z + frame.AlongZ * (hingeAtStart ? start : end) - OpenLeafClip) / length));
                    float cosine = MathF.Sqrt(1 - sine * sine);
                    float hinge = hingeAtStart ? start : end;
                    float freeAlong = hinge + (hingeAtStart ? 1 : -1) * length * cosine, freeTurned = length * sine;
                    (float, float) startAt = hingeAtStart ? (hinge, 0) : (freeAlong, freeTurned), endAt = hingeAtStart ? (freeAlong, freeTurned) : (hinge, 0);
                    float top = -0.5f + pieces.Top;
                    (float sx, _, float sz) = At(startAt.Item1, startAt.Item2, top);
                    (float ex, _, float ez) = At(endAt.Item1, endAt.Item2, top);
                    leafDepths.Add((sz + ez) / 2);
                    leaves.Add(wall with
                    {
                        Kind = DungeonFaceKind.DoorLeaf, Leaf = leaf, HeightCells = 1 - pieces.Top, Fog = Fog((sz + ez) / 2), DoorFace = mark,
                        Corners = [Project(sx, top, sz), Project(ex, top, ez), Project(ex, 0.5f, ez), Project(sx, 0.5f, sz)],
                    });
                }

                // Leaves swung out of a side wall are one behind the other: the farther is drawn first.
                int[] order = [.. Enumerable.Range(0, leaves.Count).OrderByDescending(i => leafDepths[i])];
                leaves = [.. order.Select(i => leaves[i])];
                if (away)
                    faces.AddRange(leaves);
                // The stone round the doorway, cut out of the wall's picture; a wall nearer than the picture starts has less of it.
                float openLeft = pieces.Spans[0].Start, openRight = pieces.Spans[^1].End;
                void Stone(float u0, float v0, float u1, float v1)
                {
                    u0 = Math.Max(u0, wall.StartU);
                    if (u1 <= u0)
                        return;

                    faces.Add(wall with
                    {
                        HeightCells = v1 - v0, Uv = new Vector4(u0, v0, u1, v1),
                        Corners = [Corner(u0, v0), Corner(u1, v0), Corner(u1, v1), Corner(u0, v1)],
                    });
                }

                Stone(0, 0, 1, pieces.Top);
                Stone(0, pieces.Top, openLeft, 1);
                Stone(openRight, pieces.Top, 1, 1);
                faces.Add(wall with { Kind = DungeonFaceKind.DoorFrame, DoorFace = mark });
                if (!away)
                    faces.AddRange(leaves);
            }

            // The centre of a cell is drawn after its far side wall and before any nearer wall.
            void AddExit(int right)
            {
                (int x, int y) = position.Relative(ahead, right);
                if (floor.ExitSignAt(x, y) is { } sign)
                    DungeonExitSign.Add(faces, right, back - 0.5f, sign.Swings ? exitSwing : 0, exitSpin, sign.Lit, unlitGlow,
                        exitYaw, ClipDistance, Project, Fog);
            }

            // The side between the cells at lateral boundary - 1 and boundary, seen from the party's own side of it.
            void AddSide(int boundary)
            {
                if (back <= sideNear)
                    return;
                int nearer = boundary >= 1 ? boundary - 1 : boundary;
                (int x, int y) = position.Relative(ahead, nearer);
                if (floor.CellAt(x, y) == DungeonCell.Rock
                    || floor.EdgeToward(x, y, boundary >= 1 ? toRight : toLeft) is var edge && edge == DungeonEdge.Open)
                    return;

                float across = boundary - 0.5f;
                Facing wallSide = boundary >= 1 ? toRight : toLeft;
                DungeonFace wall = Quad(DungeonFaceKind.Side, Fog((back + sideNear) / 2),
                    Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                    Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, null, 1,
                    WallLight(floor, x, y, wallSide), floor.IsDark(x, y));
                wall = wall with { WallStyle = floor.WallStyleAt(x, y, wallSide) };
                var sideMark = new DungeonEdgeMark(x, y, wallSide);
                DoorOpening? sideOpen = null;
                bool sideSwinging = edge == DungeonEdge.Door && openings is not null && openings.TryGetValue(sideMark, out sideOpen);
                if (sideSwinging)
                    AddSwingingDoor(wall, sideOpen!, sideMark, new WallFrame(across, front, 0, 1, boundary >= 1 ? -1 : 1, 0));
                else
                    faces.Add(wall);
                if (edge != DungeonEdge.Wall)
                {
                    var face = sideMark;
                    if (!sideSwinging)
                        faces.Add(wall with { Kind = DungeonFaceKind.SideDoor, DoorStyle = floor.DoorStyleAt(x, y, wallSide), DoorFace = face });
                    if (floor.DetailsAt(face) is { } details)
                    {
                        float mirror = boundary >= 1 ? -1 : 1;
                        AddDoorTorches(details, DungeonFaceKind.TorchSide, (x, y), wallSide, wall.Fog,
                            (u, v) => Project(across + mirror * SideTorchOut, v, front + 0.5f + mirror * u),
                            mirror < 0, u => front + 0.5f + mirror * u > ClipDistance);
                    }
                }
                AddExitReflection(x, y, nearer, back - 0.5f, new Vector2(boundary >= 1 ? 1 : -1, 0));
                // A sign bolted to this wall, along the middle of the cell's length of it. Along a wall as it is read, the
                // right-hand end is the nearer one on the party's right and the further one on its left. A torch sharing the
                // wall takes the further end: turned toward the party, one at the nearer end would stand in front of the sign.
                float middle = front + 0.5f;
                float towardParty = boundary >= 1 ? 1 : -1;
                bool torch = floor.HasTorch(x, y, wallSide);
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == wallSide)
                {
                    DungeonSign sign = DungeonSign.Of(floor.MessageAt(x, y)!);
                    (float centre, float scale) = SignPlace(sign, torch);
                    if (middle + centre - scale * sign.HalfWidth > ClipDistance)
                        AddBoard(DungeonFaceKind.SignBoardSide, floor, (x, y), Fog(middle),
                            (u, v) => Project(across, v, middle - towardParty * u), torch, -towardParty);
                }

                float torchDepth = middle + (floor.MessageWall(x, y) == wallSide ? TorchBesideSign : 0);
                if (edge == DungeonEdge.Wall && torch && torchDepth - TorchHalfWidth * SideTorchCosine > ClipDistance)
                {
                    faces.Add(Quad(DungeonFaceKind.GlowSide, Fog(middle), Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                        Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, (x, y),
                        torchSeed: DungeonFloor.TorchSeed(x, y, wallSide, 0)));
                    AddTorch(DungeonFaceKind.TorchSide, (x, y), wallSide, Fog(middle),
                        (u, v) => Project(across - towardParty * SideTorchOut + u * SideTorchSine, v, torchDepth - towardParty * u * SideTorchCosine));
                }
            }

            void AddDoorTorches(DoorDetails details, DungeonFaceKind kind, (int X, int Y) cell, Facing doorSide, float fog,
                Func<float, float, Vector2> at, bool reverse = false, Func<float, bool>? visibleAt = null)
            {
                const float offset = DungeonFloor.DoorTorchSpread, half = 0.051f;
                if (details.LeftTorch)
                    Add(-offset, 1);
                if (details.RightTorch)
                    Add(offset, 2);

                void Add(float center, int slot)
                {
                    float first = center + (reverse ? half : -half), last = center + (reverse ? -half : half);
                    if (visibleAt is not null && (!visibleAt(first) || !visibleAt(last)))
                        return;
                    faces.Add(Quad(kind, fog, at(first, -0.31f), at(last, -0.31f),
                        at(last, 0.045f), at(first, 0.045f), sign: cell, heightCells: 0.355f, torchSeed: DungeonFloor.TorchSeed(cell.X, cell.Y, doorSide, slot)));
                }
            }

            // A torch, drawn in a plane like a board: u along the wall as it is read and v up and down it, from the wall's middle.
            void AddTorch(DungeonFaceKind kind, (int X, int Y) cell, Facing side, float fog, Func<float, float, Vector2> at) =>
                faces.Add(Quad(kind, fog, at(-TorchHalfWidth, TorchTop), at(TorchHalfWidth, TorchTop),
                    at(TorchHalfWidth, TorchBottom), at(-TorchHalfWidth, TorchBottom), 0, cell, TorchBottom - TorchTop,
                    torchSeed: DungeonFloor.TorchSeed(cell.X, cell.Y, side, 0)));

            // A message's board, drawn in a plane: u runs along it (left to right as it is read) and v up and down it,
            // both from the board's middle; its size comes from its text, and from whether a torch shares its wall. mirror is -1
            // when that torch is at the left end as read.
            void AddBoard(DungeonFaceKind kind, DungeonFloor source, (int X, int Y) cell, float fog, Func<float, float, Vector2> at,
                bool besideTorch = false, float mirror = 1)
            {
                DungeonSign sign = DungeonSign.Of(source.MessageAt(cell.X, cell.Y)!);
                (float centre, float scale) = SignPlace(sign, besideTorch);
                centre *= mirror;
                float half = scale * sign.HalfWidth, bottom = sign.Top + scale * sign.Height;
                // In Darkness a sign shows only by the light where it stands: on its wall, or in the middle of its cell.
                bool dark = source.IsDark(cell.X, cell.Y);
                float light = !dark ? 0
                    : source.MessageWall(cell.X, cell.Y) is { } wall ? WallLight(source, cell.X, cell.Y, wall)
                    : source.LightAt(cell.X + 0.5f, cell.Y + 0.5f);
                faces.Add(Quad(kind, fog, at(centre - half, sign.Top), at(centre + half, sign.Top),
                    at(centre + half, bottom), at(centre - half, bottom), 0, cell, scale * sign.Height, light, dark));
            }
        }

        return faces;

        // A zero normal selects the ceiling. Other normals point from the lamp's cell to its wall.
        void AddExitReflection(int x, int y, float right, float distance, Vector2 normal)
        {
            if (floor.ExitSignAt(x, y) is not { Lit: true } sign)
                return;

            Vector3 lamp = DungeonExitSign.LampOffset(sign.Swings ? exitSwing : 0, exitYaw);
            bool ceiling = normal == Vector2.Zero;
            bool side = normal.X != 0;
            Vector3 middle = new(right + lamp.X, -0.5f + lamp.Y, distance + lamp.Z);
            if (ceiling)
                middle.Y = -0.5f;
            else if (side)
                middle.X = right + normal.X * 0.5f;
            else
                middle.Z = distance + 0.5f;

            // At wider swing settings, keep the wall reflection inside the wall segment.
            float wallHalfWidth = Math.Min(0.465f, 0.5f - MathF.Abs(side ? lamp.Z : lamp.X));
            Vector3 horizontal = side ? new Vector3(0, 0, wallHalfWidth)
                : new Vector3(ceiling ? 0.36f : wallHalfWidth, 0, 0);
            Vector3 vertical = ceiling ? new Vector3(0, 0, 0.36f) : new Vector3(0, 0.225f, 0);
            Vector3 a = middle - horizontal - vertical, b = middle + horizontal - vertical;
            Vector3 c = middle + horizontal + vertical, d = middle - horizontal + vertical;
            if (Math.Min(a.Z, Math.Min(b.Z, Math.Min(c.Z, d.Z))) < ClipDistance)
                return;

            float approach = normal.X * lamp.X + normal.Y * lamp.Z;
            float brightness = Math.Clamp(ExitLight(x, y, normal.X * 0.49f, normal.Y * 0.49f) * (1 + 2 * approach), 0, 1);
            if (brightness <= 0)
                return;

            Vector2 Screen(Vector3 p) => Project(p.X, p.Y, p.Z);
            faces.Add(new DungeonFace(ceiling ? DungeonFaceKind.ExitCeilingGlow : DungeonFaceKind.ExitWallGlow,
                [Screen(a), Screen(b), Screen(c), Screen(d)], Fog(middle.Z),
                ExitSurface: new ExitSignSurface(new Vector4(a.Z, b.Z, c.Z, d.Z), 1, brightness)));
        }
    }

    /// <summary>Makes a face with four corners on the screen.</summary>
    /// <param name="kind">What the face is.</param>
    /// <param name="fog">How far the fog covers it, from 0 (clear) to 1.</param>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="d">The fourth corner.</param>
    /// <param name="startU">Where across its texture the face starts.</param>
    /// <param name="sign">The cell whose sign it shows, if any.</param>
    /// <param name="heightCells">How many cells high it is.</param>
    /// <param name="light">The torches' light on it.</param>
    /// <param name="dark">Whether it is in a Darkness cell.</param>
    /// <param name="torchSeed">The seed of the torch it shows, for its flicker.</param>
    /// <returns>The face.</returns>
    private static DungeonFace Quad(DungeonFaceKind kind, float fog, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float startU = 0,
        (int X, int Y)? sign = null, float heightCells = 1, float light = 0, bool dark = false, int torchSeed = 0) =>
        new(kind, [a, b, c, d], fog, startU, sign, heightCells, light, dark, TorchSeed: torchSeed);

    /// <summary>Tells the torches' light on the wall of a side of a cell, at the middle of that wall.</summary>
    /// <param name="floor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The light, from 0 (dark) to 1.</returns>
    private static float WallLight(DungeonFloor floor, int x, int y, Facing side)
    {
        (int dx, int dy) = Facings.Step(side);
        // A hair inside the cell, so a wall is lit from the cell it faces, not from the one behind it.
        return floor.LightAt(x + 0.5f + dx * 0.49f, y + 0.5f + dy * 0.49f);
    }
}
