// 261212_code
// 261212_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Particles;

/// <summary>Paints the picture each particle is drawn with, from numbers alone, so it needs no graphics device.</summary>
internal static class ParticleArt
{
    /// <summary>
    /// Paints a soft round dot: white, with a solid hot core that fades smoothly to clear at its edge. A particle's colour
    /// tints it, so one picture serves every colour.
    /// </summary>
    /// <param name="size">The picture's width and height in pixels.</param>
    /// <returns>The pixels, row by row from the top left, with straight (not premultiplied) alpha.</returns>
    public static Color[] PaintDot(int size)
    {
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                var delta = new Vector2((column + 0.5f) / size - 0.5f, (row + 0.5f) / size - 0.5f);
                float distance = delta.Length() / 0.5f;
                float halo = MathF.Pow(Math.Max(0, 1 - distance), 2);
                float core = Math.Clamp((0.45f - distance) / 0.15f, 0, 1);
                pixels[row * size + column] = new Color(1f, 1f, 1f, Math.Min(1, 0.55f * halo + core));
            }
        }

        return pixels;
    }
}
