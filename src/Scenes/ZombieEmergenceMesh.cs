// 261209_code
// 261209_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Builds the colored triangles for emerging zombie arms and its displaced soil.</summary>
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

    /// <summary>Builds a jointed arm and hand as it rises, reaches or rakes across the soil.</summary>
    internal void Arm(Vector2 contact, float size, float rise, float time, float variation,
        bool leftHand, bool rakeGround, Color lighting)
    {
        float side = leftHand ? -1 : 1;
        float rake = rakeGround ? Ease((time - 0.56f) / 0.42f) : 0;
        float drag = rake * Ease((time - 1.05f) / 0.40f);
        float twitch = MathF.Sin(time * 8 + variation * 6);
        Vector2 At(float x, float y) => contact + new Vector2(side * x, y) * size;

        // Reveal the fingers first. The elbow stays buried until the forearm clears the opening.
        float burial = (1 - rise) * 0.98f;
        Vector2 elbow = At(-0.045f + rake * 0.035f, burial + 0.015f - rake * 0.16f);
        Vector2 wrist = At(0.072f + rake * 0.32f - drag * 0.14f + twitch * 0.020f,
            burial - 0.58f + rake * 0.63f - drag * 0.015f);
        Vector2 direction = Vector2.Normalize(new Vector2(
            side * (0.13f + rake * 0.78f + twitch * 0.07f), -1 + rake * 1.32f));
        Vector2 across = new Vector2(-direction.Y, direction.X) * side;
        Color Tint(Color color) => new(color.ToVector3() * lighting.ToVector3());
        Color skin = Tint(Color.Lerp(new Color(154, 146, 115), new Color(114, 129, 106), variation));
        Color bone = Tint(new Color(181, 173, 141));
        Color vein = Tint(new Color(93, 108, 92));
        Color cloth = Tint(Color.Lerp(new Color(85, 66, 53), new Color(65, 67, 51), variation));

        Vector2 cuff = Vector2.Lerp(elbow, wrist, 0.28f);
        Vector2 muscle = Vector2.Lerp(elbow, wrist, 0.44f);
        // The sleeve runs back into the opening even when the elbow lifts to rake.
        Segment(At(-0.062f, burial + 0.10f), elbow, size * 0.098f, size * 0.084f, cloth * 0.84f);
        Segment(elbow, muscle, size * 0.072f, size * 0.063f, skin * 0.92f);
        Segment(muscle, wrist, size * 0.063f, size * 0.034f, skin);
        Segment(elbow, cuff, size * 0.084f, size * 0.069f, cloth);
        Vector2 forearm = wrist - elbow;
        Vector2 seam = Vector2.Normalize(new Vector2(-forearm.Y, forearm.X)) * (size * 0.048f);
        Triangle(elbow + seam, cuff + seam, cuff + forearm * 0.10f, cloth * 0.72f);
        Triangle(elbow - seam, cuff - seam, cuff + forearm * 0.14f, cloth * 1.12f);

        // A wider knuckle line and a separate thenar pad distinguish the palm from the wrist.
        float handSize = size * (0.93f + variation * 0.14f);
        Vector2 Hand(float x, float y) => wrist + (across * x + direction * y) * handSize;
        Vector2 palm = Hand(0, 0.093f);
        Triangle(Hand(-0.035f, -0.015f), Hand(0.035f, -0.015f), palm, skin * 0.87f);
        Triangle(Hand(-0.035f, -0.015f), palm, Hand(-0.075f, 0.108f), skin * 0.88f);
        Triangle(Hand(0.035f, -0.015f), Hand(0.073f, 0.147f), palm, skin);
        Triangle(palm, Hand(0.073f, 0.147f), Hand(-0.058f, 0.169f), skin);
        Triangle(palm, Hand(-0.058f, 0.169f), Hand(-0.075f, 0.108f), skin * 0.95f);
        Ellipse(Hand(-0.052f, 0.066f), new Vector2(0.029f, 0.031f) * handSize, skin * 0.93f);

        // A rake closes the fingers together against the floor. Airborne fingers flex out of phase.
        float close = rakeGround ? 0.24f + drag * 0.60f : 0.27f + twitch * 0.16f;
        for (int finger = 0; finger < 4; finger++)
        {
            float x = -0.050f + finger * 0.034f;
            float knuckle = 0.163f - MathF.Abs(finger - 1) * 0.008f;
            float length = (finger switch { 0 => 0.126f, 1 => 0.148f, 2 => 0.132f, _ => 0.098f })
                * (0.96f + variation * 0.09f);
            float bend = close + MathF.Sin(time * 9 + finger * 0.8f) * (1 - rake) * 0.12f;
            float splay = (finger - 1.5f) * (0.017f - close * 0.008f);
            Vector2 root = Hand(x, knuckle);
            Vector2 middle = Hand(x + splay, knuckle + length * 0.46f);
            Vector2 distal = Hand(x + splay * 1.3f + bend * 0.012f, knuckle + length * (0.75f - bend * 0.17f));
            Vector2 tip = Hand(x + splay * 1.25f + bend * 0.022f, knuckle + length * (0.98f - bend * 0.34f));
            float width = handSize * (finger == 3 ? 0.011f : 0.015f);
            Segment(Hand(x * 0.57f, 0.026f), root, width * 0.17f, width * 0.24f, skin * 1.09f);
            Segment(root, middle, width, width * 0.81f, skin);
            Segment(middle, distal, width * 0.81f, width * 0.67f, skin * 0.95f);
            Segment(distal, tip, width * 0.67f, width * 0.52f, skin);
            Segment(Vector2.Lerp(distal, tip, 0.54f), tip, width * 0.30f, width * 0.26f, bone);
        }

        Vector2 thumbRoot = Hand(-0.056f, 0.055f);
        Vector2 thumbJoint = Hand(-0.102f + drag * 0.012f, 0.092f);
        Vector2 thumbTip = Hand(-0.122f + drag * 0.034f, 0.149f);
        Segment(thumbRoot, thumbJoint, handSize * 0.023f, handSize * 0.018f, skin);
        Segment(thumbJoint, thumbTip, handSize * 0.018f, handSize * 0.012f, skin);
        Segment(Vector2.Lerp(thumbJoint, thumbTip, 0.72f), thumbTip, handSize * 0.008f, handSize * 0.007f, bone);
        Segment(Vector2.Lerp(muscle, wrist, 0.3f), Hand(-0.008f, 0.013f), size * 0.003f, size * 0.002f, vein);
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
