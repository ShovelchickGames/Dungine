// 261209_code
// 261209_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Builds the colored triangles for a zombie's current pose and its displaced soil.</summary>
internal sealed class ZombieEmergenceMesh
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

    /// <summary>Builds a waist-up pose in screen space.</summary>
    internal void Body(Vector2 contact, float size, float rise, float time, float variation, bool leadRight, Color lighting)
    {
        Vector2 waist = contact + new Vector2(MathF.Sin(time * 11) * (1 - rise) * 0.045f,
            1 - rise) * size;
        float lunge = Ease((time - 1.08f) / 0.52f);
        float lean = MathF.Sin(time * 6 + variation * 5) * 0.042f * (1 - lunge * 0.5f);
        Vector2 Point(float x, float y) => waist + new Vector2(x - y * lean, y) * size;
        Color Shade(Color color) => new(color.ToVector3() * lighting.ToVector3());
        Color cloth = Shade(Color.Lerp(new Color(73, 55, 44), new Color(84, 91, 65), variation));
        Color skin = Shade(Color.Lerp(new Color(151, 156, 117), new Color(123, 140, 125), variation));
        Color shadow = Shade(new Color(39, 37, 29));
        Color sockets = Shade(new Color(42, 46, 36));
        Color eyes = Shade(new Color(210, 210, 151));

        // Ragged tunic with broad shoulders, a narrow waist and folds that sway with the trunk.
        Vector2 chest = Point(0, -0.38f);
        Vector2 left = Point(-0.24f, -0.48f), right = Point(0.24f, -0.47f);
        Triangle(chest, left, Point(-0.16f, -0.08f), cloth * 0.73f);
        Triangle(chest, Point(-0.16f, -0.08f), Point(-0.13f, 0), cloth * 0.84f);
        Triangle(chest, Point(-0.13f, 0), Point(0.15f, 0), cloth);
        Triangle(chest, Point(0.15f, 0), Point(0.18f, -0.13f), cloth * 0.86f);
        Triangle(chest, Point(0.18f, -0.13f), right, cloth * 0.78f);
        Triangle(chest, right, Point(0.09f, -0.57f), cloth);
        Triangle(chest, Point(0.09f, -0.57f), Point(-0.08f, -0.56f), cloth);
        Triangle(chest, Point(-0.08f, -0.56f), left, cloth * 0.90f);
        // Draped cloth hangs in uneven folds from the collar and catches light on the raised edges.
        for (int fold = -3; fold <= 3; fold++)
        {
            float x = fold * 0.049f;
            float offset = 0.014f * MathF.Sin(fold * 2.6f + variation * 5);
            Vector2 ridge = Point(x * 0.62f, -0.43f + MathF.Abs(x) * 0.24f);
            Vector2 hem = Point(x + offset, -0.015f - MathF.Abs(offset));
            Triangle(ridge, hem, Point(x + offset + 0.022f, -0.10f), cloth * 0.68f);
            Triangle(ridge, hem, Point(x + offset - 0.013f, -0.14f), cloth * 1.13f);
        }
        Segment(Point(0, -0.53f), Point(0, -0.72f), 0.060f * size, 0.048f * size, skin * 0.74f);
        for (int side = -1; side <= 1; side += 2)
        {
            Segment(Point(side * 0.079f, -0.566f), Point(side * 0.008f, -0.43f),
                0.027f * size, 0.013f * size, cloth * 1.20f);
            Segment(Point(side * 0.043f, -0.66f), Point(side * 0.017f, -0.55f),
                0.009f * size, 0.005f * size, skin);
        }
        float nod = MathF.Sin(time * 7 + variation * 4) * 0.13f + lunge * 0.11f;
        Vector2 head = Point(0, -0.78f - lunge * 0.03f);
        Vector2 Face(float x, float y) => head + Vector2.Transform(new Vector2(x, y) * size, Matrix.CreateRotationZ(nod));
        float jaw = 0.008f + Ease((time - 0.88f) / 0.38f) * 0.027f;
        Ellipse(Face(0, 0.055f + jaw), new Vector2(0.084f, 0.079f) * size, skin * 0.76f);
        for (int side = -1; side <= 1; side += 2)
            Ellipse(Face(side * 0.108f, 0.008f), new Vector2(0.019f, 0.036f) * size, skin * 0.85f);
        Ellipse(head, new Vector2(0.115f + variation * 0.012f, 0.145f) * size, skin);
        Ellipse(Face(0, 0.083f + jaw * 0.55f), new Vector2(0.052f, 0.016f + jaw * 0.58f) * size, sockets);
        for (int side = -1; side <= 1; side += 2)
        {
            Ellipse(Face(side * 0.052f, -0.012f), new Vector2(0.034f, 0.025f) * size, sockets);
            Ellipse(Face(side * 0.048f, -0.009f), new Vector2(0.010f, 0.007f) * size, eyes);
            Segment(Face(side * 0.080f, -0.033f), Face(side * 0.021f, -0.024f),
                0.014f * size, 0.011f * size, skin * 0.92f);
            Ellipse(Face(side * 0.068f, 0.025f), new Vector2(0.031f, 0.014f) * size, skin * 0.94f);
            Segment(Face(side * 0.083f, 0.030f), Face(side * 0.061f, 0.058f), 0.010f * size, 0.004f * size, skin * 0.70f);
        }
        Segment(Face(0, -0.018f), Face(-0.005f, 0.037f), 0.009f * size, 0.014f * size, skin * 1.12f);
        Triangle(Face(-0.015f, 0.048f), Face(0.005f, 0.004f), Face(0.027f, 0.045f), skin * 0.85f);
        for (int tooth = -2; tooth <= 2; tooth++)
            Ellipse(Face(tooth * 0.015f, 0.077f), new Vector2(0.006f, 0.009f) * size, eyes * 0.83f);

        Arm(leadRight ? -1 : 1, 0.17f);
        Arm(leadRight ? 1 : -1, 0);

        void Arm(int side, float delay)
        {
            float reach = Ease((time - 1.03f - delay) / 0.52f);
            float claw = (0.5f + 0.5f * MathF.Sin(time * 13 + side)) * reach;
            Vector2 shoulder = Point(side * 0.205f, -0.47f);
            Vector2 planted = contact + new Vector2(side * 0.32f, 0.015f) * size;
            Vector2 reaching = Point(side * (0.16f + claw * 0.035f), -0.31f - reach * 0.09f);
            Vector2 palm = Vector2.Lerp(planted, reaching, reach);
            Vector2 elbow = Vector2.Lerp(shoulder, palm, 0.53f) + new Vector2(side * (0.09f - reach * 0.015f), reach * 0.064f) * size;
            Ellipse(shoulder, new Vector2(0.071f, 0.063f) * size, cloth);
            Segment(shoulder, elbow, 0.072f * size, 0.049f * size, cloth);
            Segment(elbow, palm, (0.045f + reach * 0.018f) * size, (0.028f + reach * 0.031f) * size, skin * 0.88f);

            float scale = (0.70f + 0.59f * reach) * size;
            Ellipse(palm, new Vector2(0.050f, 0.038f) * scale, skin);
            for (int digit = 0; digit < 4; digit++)
            {
                float spread = digit - 1.5f;
                Vector2 root = palm + new Vector2(spread * 0.023f, 0.014f) * scale;
                Vector2 joint = root + new Vector2(spread * 0.008f, 0.034f - reach * 0.065f) * scale;
                Vector2 tip = joint + new Vector2(spread * 0.007f, (1 - reach) * 0.016f + claw * 0.021f - reach * 0.014f) * scale;
                Segment(root, joint, 0.010f * scale, 0.008f * scale, skin);
                Segment(joint, tip, 0.008f * scale, 0.005f * scale, skin * 0.84f);
            }
            Segment(palm, palm + new Vector2(-side * 0.058f, 0.017f - reach * 0.032f) * scale,
                0.014f * scale, 0.008f * scale, skin);
        }
    }

    /// <summary>Adds a shaded ellipse for a patch of displaced earth.</summary>
    internal void Soil(Vector2 center, float width, float height, Color color) =>
        Ellipse(center, new Vector2(width, height) * 0.5f, color);

    private static float Ease(float value)
    {
        float t = Math.Clamp(value, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private void Segment(Vector2 from, Vector2 to, float start, float end, Color color)
    {
        Vector2 axis = to - from;
        if (axis.LengthSquared() > 0.001f)
        {
            Vector2 normal = Vector2.Normalize(new Vector2(-axis.Y, axis.X));
            Vector2 nearEdge = from - normal * start, farEdge = to - normal * end;
            Color edge = color * 0.64f, ridge = color * 1.12f;
            Triangle(nearEdge, from, to, edge, ridge, ridge);
            Triangle(nearEdge, to, farEdge, edge, ridge, edge);
            Triangle(from, from + normal * start, to + normal * end, ridge, edge, edge);
            Triangle(from, to + normal * end, to, ridge, edge, ridge);
        }
        Ellipse(to, new Vector2(end), color);
    }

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
