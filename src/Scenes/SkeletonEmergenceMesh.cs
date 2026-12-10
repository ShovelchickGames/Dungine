// 261209_code
// 261209_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Builds the colored triangles for the earth displaced by an emerging skeleton.</summary>
internal sealed class SkeletonEmergenceMesh
{
    private static readonly Vector2[] Rim = [.. Enumerable.Range(0, 20).Select(index =>
    {
        float angle = index * MathHelper.TwoPi / 20;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    })];

    private VertexPositionColor[] _vertices = new VertexPositionColor[2048];
    private int _count;

    /// <summary>Clears the current triangles and reuses their storage.</summary>
    internal void Clear() => _count = 0;

    /// <summary>Submits the current triangles using the caller's effect and clip rectangle.</summary>
    internal void Draw(GraphicsDevice device)
    {
        if (_count != 0)
            device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _count / 3);
    }

    /// <summary>Adds a shaded ellipse for a patch of displaced earth.</summary>
    internal void Soil(Vector2 center, float width, float height, Color color) =>
        Ellipse(center, new Vector2(width, height) * 0.5f, color);

    private void Ellipse(Vector2 center, Vector2 radius, Color color)
    {
        for (int index = 0; index < Rim.Length; index++)
        {
            Vector2 a = Rim[index], b = Rim[(index + 1) % Rim.Length];
            Vector2 innerA = center + a * radius * 0.70f, innerB = center + b * radius * 0.70f;
            Vector2 outerA = center + a * radius, outerB = center + b * radius;
            Color midA = Light(a, 0.70f), midB = Light(b, 0.70f);
            Color edgeA = Light(a, 1), edgeB = Light(b, 1);
            Triangle(center, innerA, innerB, color, midA, midB);
            Triangle(innerA, outerA, outerB, midA, edgeA, edgeB);
            Triangle(innerA, outerB, innerB, midA, edgeB, midB);
        }

        Color Light(Vector2 direction, float distance)
        {
            float normalZ = MathF.Sqrt(1 - distance * distance);
            float diffuse = Math.Max(0, normalZ * 0.75f - distance * (direction.X * 0.40f + direction.Y * 0.52f));
            return new Color(new Vector4(color.ToVector3() * (0.50f + 0.65f * diffuse), color.A / 255f));
        }
    }

    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) => Triangle(a, b, c, color, color, color);

    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color center, Color first, Color second)
    {
        if (_count + 3 > _vertices.Length)
            Array.Resize(ref _vertices, _vertices.Length * 2);
        _vertices[_count++] = new VertexPositionColor(new Vector3(a, 0), center);
        _vertices[_count++] = new VertexPositionColor(new Vector3(b, 0), first);
        _vertices[_count++] = new VertexPositionColor(new Vector3(c, 0), second);
    }
}
