// 261208_code
// 261208_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>A light that circles a square, marking it as selected: two bright heads, opposite each other, with fading tails.</summary>
internal static class GlowOutline
{
    // The ring is drawn in pieces about this long, each with its own brightness.
    private const int PieceLength = 3;
    private const float Floor = 0.2f;

    /// <summary>How bright a point of the ring is.</summary>
    /// <param name="along">How far round the ring the point is, from 0 to 1.</param>
    /// <param name="phase">How far round the first head has travelled, from 0 to 1.</param>
    /// <returns>From a low glow to 1 at a head.</returns>
    public static float Intensity(float along, float phase)
    {
        // How far behind the nearer head the point is, as a part of the half ring between the heads.
        float behind = (phase - along) * 2;
        behind -= MathF.Floor(behind);
        return Floor + (1 - Floor) * (1 - behind) * (1 - behind);
    }

    /// <summary>Draws the light: a core just inside the square and a soft halo outside it.</summary>
    /// <param name="area">The square.</param>
    /// <param name="phase">How far round the light has travelled, from 0 to 1.</param>
    /// <param name="color">The light's colour.</param>
    /// <param name="width">The width of the core.</param>
    /// <param name="fill">Fills a rectangle with a colour.</param>
    /// <param name="halo">Whether to draw the additional layers outside the core.</param>
    public static void Draw(Rectangle area, float phase, Color color, int width, Action<Rectangle, Color> fill, bool halo = true)
    {
        Ring(area, width, 1);
        if (halo)
        {
            Rectangle outer = area;
            outer.Inflate(2, 2);
            Ring(outer, 2, 0.55f);
            outer.Inflate(2, 2);
            Ring(outer, 2, 0.25f);
        }

        void Ring(Rectangle ring, int thickness, float strength)
        {
            float around = 2f * (ring.Width + ring.Height);
            // Clockwise: along the top, down the right, back along the bottom, up the left.
            Side(0, ring.Width, (at, length) => new Rectangle(ring.X + at, ring.Y, length, thickness));
            Side(ring.Width, ring.Height - 2 * thickness, (at, length) => new Rectangle(ring.Right - thickness, ring.Y + thickness + at, thickness, length));
            Side(ring.Width + ring.Height, ring.Width, (at, length) => new Rectangle(ring.Right - at - length, ring.Bottom - thickness, length, thickness));
            Side(2 * ring.Width + ring.Height, ring.Height - 2 * thickness, (at, length) => new Rectangle(ring.X, ring.Bottom - thickness - at - length, thickness, length));

            void Side(int start, int side, Func<int, int, Rectangle> piece)
            {
                for (int at = 0; at < side; at += PieceLength)
                {
                    int length = Math.Min(PieceLength, side - at);
                    fill(piece(at, length), color * (strength * Intensity((start + at + length / 2f) / around, phase)));
                }
            }
        }
    }
}
