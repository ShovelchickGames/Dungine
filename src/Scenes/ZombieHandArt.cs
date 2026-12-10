// 261209_code
// 261209_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>Paints a clawing hand from a randomized silhouette and layered shading.</summary>
internal static class ZombieHandArt
{
    internal const int Width = 112;
    internal const int Height = 224;

    /// <summary>Paints premultiplied pixels for one hand, from its fingertips to the torn sleeve.</summary>
    /// <param name="seed">The seed for anatomy, coloring and texture.</param>
    /// <returns>A transparent sprite, in row order.</returns>
    internal static Color[] Paint(int seed)
    {
        var random = new Random(seed);
        var pixels = new Color[Width * Height];
        float center = 56 + Vary(4);
        float palmTop = 98 + Vary(8);
        float spread = 12 + Vary(1.6f);
        var skin = new Vector3(0.50f + Vary(0.045f), 0.51f + Vary(0.045f), 0.38f + Vary(0.045f));
        var cloth = new Vector3(0.26f + Vary(0.05f), 0.20f + Vary(0.025f), 0.15f + Vary(0.02f));
        var wrist = new Vector2(56, 148);
        Stroke(wrist, new Vector2(56, Height + 11), 11, 23, skin);
        Stroke(new Vector2(56, 174), new Vector2(56, Height + 18), 17, 24, cloth);
        for (int fold = 0; fold < 8; fold++)
        {
            float x = 40 + fold * 4.5f;
            Stroke(new Vector2(x, 165 + Vary(7)), new Vector2(x + Vary(6), Height + 3),
                1 + random.NextSingle(), 1.5f, cloth * (fold % 2 == 0 ? 0.65f : 1.23f));
        }

        for (int finger = 0; finger < 4; finger++)
        {
            float offset = finger - 1.5f;
            float x = center + offset * spread;
            float length = (finger switch { 0 => 60, 1 => 73, 2 => 67, _ => 51 }) + Vary(8);
            float thickness = 6.6f - finger * 0.35f + Vary(0.75f);
            var root = new Vector2(x, palmTop + MathF.Abs(offset) * 4);
            var knuckle = root + new Vector2(offset * (5 + Vary(2)), -length * 0.47f);
            var joint = knuckle + new Vector2(offset * 3 + Vary(6), -length * 0.35f);
            var tip = joint + new Vector2(5 + Vary(5), -length * 0.18f + Vary(4));
            Digit(root, knuckle, joint, tip, thickness);
        }

        var thumb = new Vector2(center - 18, palmTop + 29);
        var thumbJoint = thumb + new Vector2(-12 + Vary(3), -13 + Vary(4));
        var thumbTip = thumbJoint + new Vector2(-4 + Vary(4), -20 + Vary(6));
        Digit(thumb, thumbJoint, Vector2.Lerp(thumbJoint, thumbTip, 0.55f), thumbTip, 8);

        Stroke(wrist, new Vector2(center, palmTop + 14), 12, spread * 1.93f, skin);
        for (int tendon = -1; tendon <= 1; tendon++)
            Stroke(wrist + new Vector2(tendon * 3, -1), new Vector2(center + tendon * spread, palmTop + 17),
                0.9f, 1.5f, skin * 0.86f);

        return pixels;

        float Vary(float range) => (random.NextSingle() * 2 - 1) * range;

        void Digit(Vector2 root, Vector2 knuckle, Vector2 joint, Vector2 tip, float thickness)
        {
            Stroke(root, knuckle, thickness, thickness * 0.88f, skin * 0.91f);
            Stroke(knuckle, joint, thickness * 0.88f, thickness * 0.72f, skin);
            Stroke(joint, tip, thickness * 0.72f, thickness * 0.54f, skin * 0.95f);
            Stroke(Vector2.Lerp(joint, tip, 0.63f), tip, thickness * 0.36f, thickness * 0.25f,
                new Vector3(0.64f, 0.61f, 0.43f));
        }

        void Stroke(Vector2 start, Vector2 end, float startRadius, float endRadius, Vector3 color)
        {
            Vector2 axis = end - start;
            Vector2 normal = Vector2.Normalize(new Vector2(axis.Y, -axis.X));
            float lengthSquared = axis.LengthSquared();
            float reach = Math.Max(startRadius, endRadius) + 1;
            int left = Math.Max(0, (int)(Math.Min(start.X, end.X) - reach));
            int right = Math.Min(Width - 1, (int)(Math.Max(start.X, end.X) + reach));
            int top = Math.Max(0, (int)(Math.Min(start.Y, end.Y) - reach));
            int bottom = Math.Min(Height - 1, (int)(Math.Max(start.Y, end.Y) + reach));

            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f) - start;
                float along = Math.Clamp(Vector2.Dot(point, axis) / lengthSquared, 0, 1);
                float radius = MathHelper.Lerp(startRadius, endRadius, along);
                Vector2 offset = point - axis * along;
                float distance = offset.Length();
                float coverage = Math.Clamp(radius - distance + 0.5f, 0, 1);
                if (coverage <= 0)
                    continue;

                float side = Vector2.Dot(offset, normal) / radius;
                float ripple = MathF.Sin(x * 0.34f + seed % 31) * MathF.Sin(y * 0.31f + x * 0.1f);
                uint grain = unchecked((uint)(seed ^ (x * 73856093) ^ (y * 19349663)) * 2654435761u);
                float light = 1.05f - 0.28f * distance / radius + side * 0.16f
                    + ripple * 0.085f + ((grain >> 24) / 255f - 0.5f) * 0.12f;
                Vector3 rgb = color * light;
                int index = y * Width + x;
                pixels[index] = new Color(new Vector4(rgb * coverage, coverage) + pixels[index].ToVector4() * (1 - coverage));
            }
        }
    }
}
