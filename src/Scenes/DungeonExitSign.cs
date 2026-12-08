// 261208_code
// 261208_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>Perspective and texture coordinates for the rigid parts of the swinging exit sign.</summary>
/// <param name="Depths">The camera distance of each corner, in order.</param>
/// <param name="EndU">The end of this segment on the repeated cylinder texture.</param>
/// <param name="Brightness">The segment's brightness as it curves away from the viewer.</param>
internal readonly record struct ExitSignSurface(Vector4 Depths, float EndU, float Brightness);

/// <summary>Builds a ceiling chain and a short, closed cylinder in camera space.</summary>
internal static class DungeonExitSign
{
    private const float Ceiling = -0.5f;
    private const float ChainLength = 0.24f;
    private const float Radius = 0.22f;
    private const float Height = 0.18f;
    // The glow stays well inside the sign's own square.
    private const float HaloHalfWidth = 0.45f, HaloHalfHeight = 0.3f;
    private const int SidesPerLabel = 6, Labels = 4;

    /// <summary>Paints the glow around a lit sign: white, strongest in the middle and nothing at the edges; its colour comes from where it is drawn.</summary>
    /// <param name="size">The picture's width and height in pixels.</param>
    /// <returns>The pixels, row by row, with straight alpha.</returns>
    public static Color[] PaintHalo(int size)
    {
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                float distance = (new Vector2((column + 0.5f) / size, (row + 0.5f) / size) - new Vector2(0.5f)).Length() * 2;
                float strength = distance >= 1 ? 0 : (1 - distance) * (1 - distance);
                pixels[row * size + column] = new Color(1f, 1f, 1f, strength);
            }
        }

        return pixels;
    }

    /// <summary>Gets the displacement from the ceiling mount to the bulb in camera space.</summary>
    /// <param name="angle">The swing angle in radians.</param>
    /// <param name="yaw">The camera's quarter turns relative to the sign.</param>
    /// <returns>The offset to the centre of the cylinder.</returns>
    public static Vector3 LampOffset(float angle, float yaw) =>
        Vector3.Transform(new Vector3(0, ChainLength + Height / 2, 0), Orientation(angle, yaw));

    /// <summary>Builds the orientation shared by the sign and its projected light.</summary>
    /// <param name="angle">The swing angle in radians.</param>
    /// <param name="yaw">The camera's quarter turns relative to the sign.</param>
    /// <returns>The rotation about the ceiling mount.</returns>
    private static Matrix Orientation(float angle, float yaw) =>
        Matrix.CreateRotationZ(angle) * Matrix.CreateRotationY(yaw);

    /// <summary>Projects the sign at a cell's centre and adds its visible surfaces in painter order.</summary>
    /// <param name="faces">The view's surfaces.</param>
    /// <param name="x">The lateral distance to the cell centre.</param>
    /// <param name="depth">The forward distance to the cell centre.</param>
    /// <param name="angle">The pendulum angle in radians.</param>
    /// <param name="spin">How far the lettering has turned about the light, in radians.</param>
    /// <param name="lit">Whether the sign gives light: it is drawn at full brightness with a glow around it.</param>
    /// <param name="unlitBrightness">How bright it is drawn if not.</param>
    /// <param name="yaw">The camera's quarter turns relative to the sign.</param>
    /// <param name="clip">The view's near plane.</param>
    /// <param name="project">Projects a camera-space point to the screen.</param>
    /// <param name="fog">Gets the fog at a distance.</param>
    public static void Add(List<DungeonFace> faces, float x, float depth, float angle, float spin, bool lit, float unlitBrightness, float yaw, float clip,
        Func<float, float, float, Vector2> project, Func<float, float> fog)
    {
        if (depth <= clip + Radius + (ChainLength + Height) * MathF.Abs(MathF.Sin(angle)))
            return;

        var orientation = Orientation(angle, yaw);
        var hinge = new Vector3(x, Ceiling, depth);
        Vector3 At(float across, float down, float forward) =>
            hinge + Vector3.Transform(new Vector3(across, down, forward), orientation);

        float glow = lit ? 1 : unlitBrightness;
        if (lit)
        {
            // First, so that the sign is drawn over the middle of its own glow.
            Vector3 middle = hinge + LampOffset(angle, yaw);
            Vector3 across = new(HaloHalfWidth, 0, 0), down = new(0, HaloHalfHeight, 0);
            AddFace(DungeonFaceKind.ExitGlow, middle - across - down, middle + across - down, middle + across + down, middle - across + down);
        }

        // Each link is an oval ring. Alternating narrow rings show the adjoining links edge-on.
        const int links = 6, linkSegments = 8;
        for (int link = 0; link < links; link++)
        {
            float down = (link + 0.5f) * ChainLength / links;
            const float width = 0.016f;
            for (int segment = 0; segment < linkSegments; segment++)
            {
                float a = MathHelper.TwoPi * segment / linkSegments;
                float b = MathHelper.TwoPi * (segment + 1) / linkSegments;
                Vector3 Ring(float t, float thickness)
                {
                    float across = width * MathF.Cos(t) * thickness;
                    float y = down + 0.026f * MathF.Sin(t) * thickness;
                    return link % 2 == 0 ? At(across, y, 0) : At(0, y, across);
                }
                AddFace(DungeonFaceKind.ExitChain, Ring(a, 1), Ring(b, 1), Ring(b, 0.59f), Ring(a, 0.59f),
                    brightness: segment < linkSegments / 2 ? 1 : 0.65f);
            }
        }

        const int sides = SidesPerLabel * Labels;
        for (int i = 0; i < sides; i++)
        {
            Vector3 a = Rim(i, ChainLength + Height), b = Rim(i + 1, ChainLength + Height);
            Vector3 centre = At(0, ChainLength + Height, 0);
            AddFace(DungeonFaceKind.ExitCap, centre, a, b, b, brightness: glow);
        }

        for (int i = 0; i < sides; i++)
        {
            Vector3 a = Rim(i, ChainLength), b = Rim(i + 1, ChainLength);
            Vector3 c = Rim(i + 1, ChainLength + Height), d = Rim(i, ChainLength + Height);
            Vector3 normal = Vector3.Normalize(Vector3.Cross(d - a, b - a));
            float facing = Vector3.Dot(normal, Vector3.Normalize(-(a + c) / 2));
            if (facing <= 0)
                continue;

            int slice = i % SidesPerLabel;
            AddFace(DungeonFaceKind.ExitCylinder, a, b, c, d, slice / (float)SidesPerLabel,
                (slice + 1f) / SidesPerLabel, glow * (0.78f + 0.22f * facing));
        }

        Vector3 Rim(int index, float down)
        {
            float t = MathHelper.TwoPi * (index - SidesPerLabel / 2f) / sides + spin;
            return At(Radius * MathF.Sin(t), down, -Radius * MathF.Cos(t));
        }

        void AddFace(DungeonFaceKind kind, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            float startU = 0, float endU = 1, float brightness = 1)
        {
            Vector2 Screen(Vector3 p) => project(p.X, p.Y, p.Z);
            faces.Add(new DungeonFace(kind, [Screen(a), Screen(b), Screen(c), Screen(d)], fog(depth), startU,
                ExitSurface: new ExitSignSurface(new Vector4(a.Z, b.Z, c.Z, d.Z), endU, brightness)));
        }
    }
}
