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
        new(-1, new(90, 98), new(101, 239)),
        new(0, new(75, 82), new(57, 40)),
        new(0, new(26, 110), new(16, 187)),
        new(2, new(16, 187), new(31, 249)),
        new(3, new(31, 249), new(38, 301)),
        new(0, new(124, 104), new(145, 177)),
        new(5, new(145, 177), new(187, 245)),
        new(6, new(187, 245), new(188, 292)),
        new(0, new(73, 249), new(70, 333)),
        new(8, new(70, 333), new(44, 454)),
        new(9, new(44, 454), new(33, 505)),
        new(0, new(132, 252), new(124, 342)),
        new(11, new(124, 342), new(101, 438)),
        new(12, new(101, 438), new(142, 463))
    ];

    private readonly record struct Bone(int Parent, Vector2 Joint, Vector2 End);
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

            indices.Add(Vertex(first));
            indices.Add(Vertex(second));
            indices.Add(Vertex(third));
        }

        int Vertex(int index)
        {
            if (lookup[index] >= 0)
                return lookup[index];

            var point = new Vector2(index % columns * SampleStep, Math.Min(index / columns * SampleStep, ArtHeight - 1));
            int closest = 0;
            float shortest = float.MaxValue;
            for (int bone = 0; bone < Bones.Length; bone++)
            {
                Vector2 axis = Bones[bone].End - Bones[bone].Joint;
                Vector2 fromJoint = point - Bones[bone].Joint;
                float position = Math.Clamp(Vector2.Dot(fromJoint, axis) / axis.LengthSquared(), 0, 1);
                float distance = (fromJoint - axis * position).LengthSquared();
                // The side ribs and pelvic flares follow the chest and hips through the climb.
                if (bone == 0 && point.Y is > 94 and < 252 && point.X is > 44 and < 136)
                    distance *= 0.10f;
                if (distance < shortest)
                {
                    shortest = distance;
                    closest = bone;
                }
            }

            int neighbor = closest;
            float blend = 0;
            for (int child = 1; child < Bones.Length; child++)
            {
                Bone joint = Bones[child];
                if (joint.Parent != closest && child != closest)
                    continue;

                float weight = 0.5f * (1 - Math.Clamp(Vector2.Distance(point, joint.Joint) / 19f, 0, 1));
                if (weight > blend)
                {
                    blend = weight;
                    neighbor = child == closest ? joint.Parent : child;
                }
            }

            lookup[index] = skin.Count;
            skin.Add(new SkinVertex(point, Pixel(index), closest, neighbor, blend));
            return lookup[index];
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
        Span<float> angles = [sway + brace * 0.045f, -brace * 0.27f - sway, brace * 0.92f, brace * 0.73f,
            -brace * 0.40f, -brace * 0.55f, -brace * 0.66f, brace * 0.33f,
            step * 0.29f, -step * 0.50f, step * 0.19f, -step * 0.17f, step * 0.27f, -step * 0.10f];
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
