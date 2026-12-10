// 261209_code
// 261209_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Animates the reference skeleton as a vertex-colored mesh.</summary>
internal sealed class SkeletonEmergenceRig
{
    private const int ArtWidth = 215;
    private const int ArtHeight = 518;
    private const int SampleStep = 2;

    // The coordinates are in pixels of Skeletons-Emergence.png. Parent joints precede their children.
    private static readonly Bone[] Bones =
    [
        new(-1, new(90, 98)),
        new(0, new(75, 82)),
        new(0, new(26, 110)),
        new(2, new(16, 187)),
        new(3, new(31, 249)),
        new(0, new(124, 104)),
        new(5, new(145, 177)),
        new(6, new(187, 245)),
        new(0, new(73, 249)),
        new(8, new(70, 333)),
        new(9, new(44, 454)),
        new(0, new(132, 252)),
        new(11, new(124, 342)),
        new(12, new(101, 438))
    ];

    private readonly record struct Bone(int Parent, Vector2 Joint);
    private readonly record struct SkinVertex(Vector2 Rest, Color Pigment, int Bone, int Neighbor, float NeighborWeight);

    private readonly SkinVertex[] _skin;
    private readonly VertexPositionColor[] _posed;
    private readonly int[] _indices;

    /// <summary>Samples the source art into a mesh with a two-pixel grid and weighted joints.</summary>
    internal SkeletonEmergenceRig(Color[] pixels)
    {
        if (pixels.Length != ArtWidth * ArtHeight)
            throw new InvalidDataException($"Skeletons-Emergence.png must be {ArtWidth} by {ArtHeight} pixels.");

        var skin = new List<SkinVertex>();
        var indices = new List<int>();
        int columns = (ArtWidth - 1) / SampleStep + 1;
        int rows = ArtHeight / SampleStep + 1;
        var lookup = new int[columns * rows];
        Array.Fill(lookup, -1);
        for (int row = 0; row < rows - 1; row++)
        for (int column = 0; column < columns - 1; column++)
        {
            int topLeft = row * columns + column;
            int topRight = topLeft + 1, bottomLeft = topLeft + columns, bottomRight = bottomLeft + 1;
            AddTriangle(topLeft, topRight, bottomRight);
            AddTriangle(topLeft, bottomRight, bottomLeft);
        }

        _skin = skin.ToArray();
        _posed = new VertexPositionColor[_skin.Length];
        _indices = indices.ToArray();

        Color Pixel(int index) => pixels[Math.Min(index / columns * SampleStep, ArtHeight - 1) * ArtWidth + index % columns * SampleStep];

        void AddTriangle(int first, int second, int third)
        {
            if (Math.Max(Pixel(first).A, Math.Max(Pixel(second).A, Pixel(third).A)) < 12)
                return;

            int a = Vertex(first), b = Vertex(second), c = Vertex(third);
            int group = ArmGroup(skin[a].Bone, skin[a].Neighbor);
            // Below the shoulders, an arm and the ribs can be only a pixel apart in the source.
            // Connecting their edges would stretch those triangles across the gap as the elbow moves.
            if (skin[a].Rest.Y >= 132 &&
                (group != ArmGroup(skin[b].Bone, skin[b].Neighbor) || group != ArmGroup(skin[c].Bone, skin[c].Neighbor)))
                return;

            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        int Vertex(int index)
        {
            if (lookup[index] >= 0)
                return lookup[index];

            var point = new Vector2(index % columns * SampleStep, Math.Min(index / columns * SampleStep, ArtHeight - 1));
            (int bone, int neighbor, float weight) = Bind(point);
            lookup[index] = skin.Count;
            skin.Add(new SkinVertex(point, Pixel(index), bone, neighbor, weight));
            return lookup[index];
        }
    }

    private static int ArmGroup(int bone, int neighbor) => Math.Max(bone, neighbor) switch
    {
        >= 2 and <= 4 => 1,
        >= 5 and <= 7 => 2,
        _ => 0,
    };

    private static (int Bone, int Neighbor, float Weight) Bind(Vector2 point)
    {
        float leftEdge = MathHelper.Lerp(41, 55, Ease((point.Y - 150) / 75));
        float rightEdge = MathHelper.Lerp(130, 152, Ease((point.Y - 138) / 78));
        if (point.Y < 91)
            return (1, 0, Ease((point.Y - 64) / 27));

        // The bone silhouettes are separated by clear gaps below the shoulders and pelvis.
        // Blend at each joint so triangles over joints bend with both bones.
        if (point.Y < 310 && point.X < leftEdge)
            return Arm(2);
        if (point.X > rightEdge && point.Y < 310)
            return Arm(5);
        if (point.Y > 246)
        {
            int hip = point.X < 101 ? 8 : 11;
            if (point.Y < 275)
                return (0, hip, Ease((point.Y - 246) / 29));
            return AlongLimb(hip, hip + 1, hip + 2);
        }

        return (0, 0, 0);

        (int, int, float) Arm(int shoulder)
        {
            if (point.Y < 132)
                return (0, shoulder, Ease((point.Y - Bones[shoulder].Joint.Y + 8) / 30));

            return AlongLimb(shoulder, shoulder + 1, shoulder + 2);
        }

        (int, int, float) AlongLimb(int upper, int lower, int extremity)
        {
            float bend = Bones[lower].Joint.Y;
            float end = Bones[extremity].Joint.Y;
            if (point.Y < bend + 13)
                return (upper, lower, Ease((point.Y - bend + 13) / 26));

            return (lower, extremity, Ease((point.Y - end + 12) / 24));
        }
    }

    /// <summary>Updates the pose and emits the indexed mesh in the dungeon view.</summary>
    internal void Draw(GraphicsDevice device, Vector2 ground, float size, float rise, float time, Color lighting)
    {
        Pose(ground, size, rise, time, lighting);
        device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _posed, 0, _posed.Length, _indices, 0, _indices.Length / 3);
    }

    private void Pose(Vector2 ground, float size, float rise, float time, Color lighting)
    {
        float brace = Ease((time - 0.32f) / 0.45f) * (1 - Ease((time - 1.03f) / 0.72f));
        float step = Ease((time - 1.02f) / 0.37f) * (1 - Ease((time - 1.40f) / 0.68f));
        float sway = MathF.Sin(time * 3.7f) * 0.027f;
        Span<float> angles = [sway + brace * 0.045f, -brace * 0.27f - sway, brace * 0.48f, brace * 0.35f,
            -brace * 0.40f, -brace * 0.35f, -brace * 0.40f, brace * 0.33f,
            step * 0.14f, -step * 0.24f, step * 0.19f, -step * 0.17f, step * 0.27f, -step * 0.10f];
        Span<Matrix> transforms = stackalloc Matrix[Bones.Length];
        for (int index = 0; index < Bones.Length; index++)
        {
            Bone bone = Bones[index];
            Matrix rotation = Matrix.CreateTranslation(-bone.Joint.X, -bone.Joint.Y, 0)
                * Matrix.CreateRotationZ(angles[index]) * Matrix.CreateTranslation(bone.Joint.X, bone.Joint.Y, 0);
            transforms[index] = bone.Parent < 0 ? rotation : rotation * transforms[bone.Parent];
        }

        float scale = size / (ArtHeight - 10);
        Vector2 offset = ground - new Vector2(103, ArtHeight - 8) * scale + new Vector2(0, size * (1 - rise));
        Vector3 tint = lighting.ToVector3();
        for (int index = 0; index < _skin.Length; index++)
        {
            SkinVertex vertex = _skin[index];
            Vector2 position = Vector2.Transform(vertex.Rest, transforms[vertex.Bone]);
            position = Vector2.Lerp(position, Vector2.Transform(vertex.Rest, transforms[vertex.Neighbor]), vertex.NeighborWeight);
            Color color = new(new Vector4(vertex.Pigment.ToVector3() * tint, vertex.Pigment.A / 255f));
            _posed[index] = new VertexPositionColor(new Vector3(position * scale + offset, 0), color);
        }
    }

    private static float Ease(float value)
    {
        float t = Math.Clamp(value, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
