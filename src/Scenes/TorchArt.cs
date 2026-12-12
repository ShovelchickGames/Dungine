// 261212_code
// 261212_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// Paints the picture of a wall torch, pixel by pixel from numbers alone, so it needs no graphics device. The torch is
/// upright in an iron plate bolted to the wall: a tapering wooden handle with grain, two iron bands, a head of
/// pitch-soaked cloth with glowing ember crevices, a turbulent blackbody flame with rising sparks and faint soot wisps,
/// and a soft orange glow around it. Everything outside the torch and its glow is clear.
/// </summary>
internal static class TorchArt
{
    /// <summary>Paints the torch.</summary>
    /// <param name="width">The picture's width in pixels.</param>
    /// <param name="height">The picture's height in pixels; the torch is tallest at twice its width.</param>
    /// <param name="rise">How tall the flame stands, from 0 (low, wide and dim) to 1 (tall, thin and bright); 0.5 is the usual.</param>
    /// <param name="sway">Which way the flame's tip leans, from 0 (left) to 1 (right); 0.5 is upright.</param>
    /// <param name="phase">The flame's phase, from 0 to 1 over its loop.</param>
    /// <param name="fixture">An optional premultiplied picture of the torch and bracket.</param>
    /// <returns>The pixels, row by row from the top left, with straight (not premultiplied) alpha.</returns>
    public static Color[] Paint(int width, int height, float rise = 0.5f, float sway = 0.5f, float phase = 0, Color[]? fixture = null)
    {
        var pixels = new Color[width * height];
        float edge = 1f / width;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                var p = new Vector2((column + 0.5f) / width, (row + 0.5f) / height);
                Vector4 pixel = Vector4.Zero;
                Glow(ref pixel, p, rise);
                if (fixture is null)
                {
                    Plate(ref pixel, p, edge);
                    Handle(ref pixel, p, edge);
                    Bands(ref pixel, p, edge);
                    Head(ref pixel, p, edge);
                }
                else
                {
                    Color art = fixture[row * width + column];
                    if (art.A > 0)
                    {
                        Vector3 lit = ApplyFixtureLighting(art.ToVector3() * (255f / art.A), p, rise);
                        Over(ref pixel, lit, art.A / 255f);
                    }
                }
                Embers(ref pixel, p, rise);
                Flame(ref pixel, p, edge, rise, sway, phase);
                Sparks(ref pixel, p, edge, rise, sway, phase);
                pixels[row * width + column] = new Color(pixel.X, pixel.Y, pixel.Z, pixel.W);
            }
        }

        return pixels;
    }

    /// <summary>Paints a frame from a continuous repeating flame cycle.</summary>
    internal static Color[] PaintFrame(int width, int height, float phase, Color[]? fixture)
    {
        float angle = MathHelper.TwoPi * phase;
        float rise = 0.5f + 0.27f * MathF.Sin(3 * angle) + 0.16f * MathF.Sin(7 * angle + 0.4f);
        float sway = 0.5f + 0.25f * MathF.Sin(2 * angle + 1.3f) + 0.18f * MathF.Sin(5 * angle);
        return Paint(width, height, rise, sway, phase, fixture);
    }

    /// <summary>
    /// Paints the glow a torch throws on the wall round it: warm amber-orange, brightest at a point a quarter of the way
    /// down the picture (where a torch's flame is on a wall) and fading smoothly into the stone. It is drawn by adding it
    /// to the wall.
    /// </summary>
    /// <param name="size">The picture's width and height in pixels.</param>
    /// <returns>The pixels, row by row from the top left, with straight alpha.</returns>
    public static Color[] PaintGlow(int size)
    {
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                var delta = new Vector2((column + 0.5f) / size, (row + 0.5f) / size) - new Vector2(0.5f, 0.25f);
                // Slightly taller upward thermal plume above the flame.
                float yScale = delta.Y < 0 ? 0.92f : 1.05f;
                float distance = new Vector2(delta.X, delta.Y * yScale).Length() / 0.5f;
                if (distance >= 1)
                {
                    pixels[row * size + column] = Color.Transparent;
                    continue;
                }

                float falloff = MathF.Pow(1f - distance, 2.2f);
                float core = MathF.Pow(MathF.Max(0f, 1f - distance * 2.1f), 2f);
                float strength = Math.Clamp(falloff * 0.52f + core * 0.28f, 0f, 1f);
                Vector3 colour = Vector3.Lerp(new Vector3(0.96f, 0.36f, 0.06f), new Vector3(1.0f, 0.72f, 0.26f), core);
                pixels[row * size + column] = new Color(colour.X, colour.Y, colour.Z, strength);
            }
        }

        return pixels;
    }

    /// <summary>Lays a colour with some cover over what is there, keeping the result straight-alpha.</summary>
    /// <param name="below">What is there, which becomes the result.</param>
    /// <param name="color">The colour laid over.</param>
    /// <param name="cover">How much it covers, from 0 to 1.</param>
    private static void Over(ref Vector4 below, Vector3 color, float cover)
    {
        cover = Math.Clamp(cover, 0, 1);
        if (cover <= 0)
            return;

        float alpha = cover + below.W * (1 - cover);
        Vector3 mixed = (color * cover + new Vector3(below.X, below.Y, below.Z) * below.W * (1 - cover)) / alpha;
        below = new Vector4(mixed, alpha);
    }

    /// <summary>Gives the cover of a shape from its signed distance (negative inside), with an edge about a pixel wide.</summary>
    /// <param name="distance">The signed distance to the shape.</param>
    /// <param name="edge">The width of the edge.</param>
    /// <returns>The cover, from 0 to 1.</returns>
    private static float Cover(float distance, float edge) => Math.Clamp(0.5f - distance / edge, 0, 1);

    /// <summary>Gives the signed distance to a box with rounded corners (negative inside).</summary>
    /// <param name="p">The point.</param>
    /// <param name="centre">The box's centre.</param>
    /// <param name="half">Half the box's size.</param>
    /// <param name="round">The radius of its corners.</param>
    /// <returns>The distance.</returns>
    private static float Box(Vector2 p, Vector2 centre, Vector2 half, float round)
    {
        Vector2 q = new(MathF.Abs(p.X - centre.X) - half.X + round, MathF.Abs(p.Y - centre.Y) - half.Y + round);
        return Vector2.Max(q, Vector2.Zero).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - round;
    }

    /// <summary>Gives a near signed distance to an ellipse (negative inside).</summary>
    /// <param name="p">The point.</param>
    /// <param name="centre">The ellipse's centre.</param>
    /// <param name="radius">Its radii across and down.</param>
    /// <returns>The distance.</returns>
    private static float Ellipse(Vector2 p, Vector2 centre, Vector2 radius) =>
        (((p - centre) / radius).Length() - 1) * MathF.Min(radius.X, radius.Y);

    /// <summary>Gives a steady scatter of numbers from 0 to 1 for a pair of whole numbers, for grain, pitting, and noise.</summary>
    /// <param name="a">The first number.</param>
    /// <param name="b">The second number.</param>
    /// <returns>The same number for the same pair.</returns>
    private static float Hash(int a, int b)
    {
        uint h = (uint)(a * 374761393 + b * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
    }

    /// <summary>Gives smooth 2D value noise in [0, 1].</summary>
    /// <param name="x">The place across.</param>
    /// <param name="y">The place down.</param>
    /// <returns>The noise.</returns>
    private static float Noise2D(float x, float y)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        float ux = fx * fx * (3f - 2f * fx);
        float uy = fy * fy * (3f - 2f * fy);

        float a = Hash(ix, iy);
        float b = Hash(ix + 1, iy);
        float c = Hash(ix, iy + 1);
        float d = Hash(ix + 1, iy + 1);
        return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
    }

    /// <summary>Gives three-octave fractal Brownian motion in [0, 1].</summary>
    /// <param name="x">The place across.</param>
    /// <param name="y">The place down.</param>
    /// <returns>The noise.</returns>
    private static float Fbm(float x, float y) =>
        0.56f * Noise2D(x, y)
        + 0.29f * Noise2D(x * 2.03f + 17.3f, y * 2.03f + 9.1f)
        + 0.15f * Noise2D(x * 4.11f + 31.7f, y * 4.11f + 23.4f);

    /// <summary>Gives seamlessly looping upward-advected turbulence over phase in [0, 1).</summary>
    /// <param name="x">The place across.</param>
    /// <param name="y">The place down.</param>
    /// <param name="phase">Where in the loop, from 0 to 1.</param>
    /// <param name="scroll">How far the noise rises over one loop.</param>
    /// <returns>The turbulence, in [0, 1].</returns>
    private static float LoopingTurbulence(float x, float y, float phase, float scroll)
    {
        float p0 = phase - MathF.Floor(phase);
        float p1 = p0 + 0.5f;
        if (p1 >= 1f)
            p1 -= 1f;

        float n0 = Fbm(x, y + p0 * scroll);
        float n1 = Fbm(x + 11.7f, y + p1 * scroll + 5.3f);
        float w = 1f - MathF.Abs(2f * p0 - 1f);
        return n0 * w + n1 * (1f - w);
    }

    /// <summary>Adds pulsing ember glow in charred crevices and warm firelight bounce onto the fixture texture.</summary>
    /// <param name="albedo">The fixture's own colour.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="rise">How high the flame stands at this moment, from 0 to 1.</param>
    /// <returns>The lit colour.</returns>
    private static Vector3 ApplyFixtureLighting(Vector3 albedo, Vector2 p, float rise)
    {
        // Warm directional bounce from the flame above onto the top of the handle, bands, and bracket.
        float dist = (p - new Vector2(0.5f, 0.34f)).Length();
        float bounce = MathF.Exp(-dist * 4.2f) * (0.28f + 0.22f * rise);
        Vector3 lit = albedo * (Vector3.One + new Vector3(1.1f, 0.52f, 0.14f) * bounce);

        // Incandescent ember glow inside the dark charred crevices near the top of the pitch-soaked head.
        if (p.Y is > 0.31f and < 0.43f)
        {
            float rim = 1f - Math.Clamp((p.Y - 0.31f) / 0.10f, 0f, 1f);
            float lum = 0.299f * albedo.X + 0.587f * albedo.Y + 0.114f * albedo.Z;
            float crevice = Math.Clamp((0.36f - lum) / 0.36f, 0f, 1f);
            float ember = rim * rim * (0.35f + 0.65f * crevice) * (0.45f + 0.55f * rise);
            lit += new Vector3(1.0f, 0.34f, 0.04f) * ember;
        }

        return Vector3.Clamp(lit, Vector3.Zero, Vector3.One);
    }

    /// <summary>Lays the soft light the flame throws on the wall around it.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="rise">How high the flame stands at this moment, from 0 to 1.</param>
    private static void Glow(ref Vector4 pixel, Vector2 p, float rise)
    {
        float distance = (p - new Vector2(0.5f, 0.22f)).Length() / 0.5f;
        if (distance < 1)
            Over(ref pixel, new Vector3(1f, 0.52f, 0.14f), (0.30f + 0.18f * rise) * MathF.Pow(1 - distance, 2.1f));
    }

    /// <summary>Lays the iron plate on the wall at the foot, with two rivets.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    private static void Plate(ref Vector4 pixel, Vector2 p, float edge)
    {
        float plate = Box(p, new Vector2(0.5f, 0.93f), new Vector2(0.21f, 0.05f), 0.025f);
        float shade = 0.75f + 0.25f * (1 - Math.Clamp((p.Y - 0.88f) / 0.1f, 0, 1));
        Over(ref pixel, new Vector3(0.2f, 0.2f, 0.23f) * shade + new Vector3(0.05f) * (1 - Math.Clamp(plate / -0.03f, 0, 1)), Cover(plate, edge));
        foreach (float x in (ReadOnlySpan<float>)[0.35f, 0.65f])
        {
            float rivet = (p - new Vector2(x, 0.93f)).Length() - 0.02f;
            Over(ref pixel, new Vector3(0.52f, 0.52f, 0.56f), Cover(rivet, edge));
        }
    }

    /// <summary>Lays the wooden handle, a little wider at its foot, shaded across and grained along it.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    private static void Handle(ref Vector4 pixel, Vector2 p, float edge)
    {
        const float top = 0.40f, bottom = 0.92f;
        if (p.Y < top - 0.02f || p.Y > bottom)
            return;

        float half = 0.048f + 0.018f * (p.Y - top) / (bottom - top);
        float across = (p.X - 0.5f) / half;
        float cover = Cover(MathF.Abs(p.X - 0.5f) - half, edge);
        float shade = Math.Clamp(0.5f + 0.5f * (1 - across) * 0.5f + 0.1f, 0.25f, 1);
        float grain = 0.88f + 0.12f * MathF.Sin(p.Y * 95 + p.X * 11) + 0.1f * (Hash((int)(p.X * 400), (int)(p.Y * 40)) - 0.5f);
        var wood = new Vector3(0.47f, 0.3f, 0.16f) * shade * grain;
        // The cloth's embers warm the wood just under the head.
        wood = Vector3.Lerp(wood, new Vector3(0.95f, 0.45f, 0.12f), 0.3f * MathF.Exp(-(p.Y - top) * 14));
        Over(ref pixel, wood, cover);
    }

    /// <summary>Lays two iron bands round the handle.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    private static void Bands(ref Vector4 pixel, Vector2 p, float edge)
    {
        foreach (float y in (ReadOnlySpan<float>)[0.60f, 0.77f])
        {
            float half = 0.048f + 0.018f * (y - 0.40f) / 0.52f + 0.022f;
            float band = Box(p, new Vector2(0.5f, y), new Vector2(half, 0.02f), 0.008f);
            float across = (p.X - 0.5f) / half;
            Vector3 iron = new Vector3(0.2f, 0.2f, 0.23f) + new Vector3(0.3f) * MathF.Exp(-MathF.Pow(across + 0.45f, 2) * 14);
            Over(ref pixel, iron, Cover(band, edge));
        }
    }

    /// <summary>Lays the head: cloth soaked in pitch, bound in bands, glowing at the rim where the flame feeds on it.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    private static void Head(ref Vector4 pixel, Vector2 p, float edge)
    {
        float cup = Box(p, new Vector2(0.5f, 0.435f), new Vector2(0.095f, 0.022f), 0.01f);
        Over(ref pixel, new Vector3(0.2f, 0.2f, 0.23f) + new Vector3(0.12f) * (1 - Math.Clamp((p.X - 0.4f) / 0.2f, 0, 1)), Cover(cup, edge));

        float head = Ellipse(p, new Vector2(0.5f, 0.375f), new Vector2(0.115f, 0.085f));
        float cover = Cover(head, edge);
        if (cover <= 0)
            return;

        float across = (p.X - 0.5f) / 0.115f;
        float round = MathF.Sqrt(MathF.Max(0, 1 - across * across));
        float wrap = 0.85f + 0.15f * MathF.Sin((p.Y + across * 0.05f) * 120);
        float pitting = 0.85f + 0.3f * Hash((int)(p.X * 120), (int)(p.Y * 120));
        Vector3 cloth = new Vector3(0.2f, 0.13f, 0.09f) * (0.55f + 0.45f * round) * wrap * pitting;
        float rim = 1 - Math.Clamp((p.Y - 0.29f) / 0.07f, 0, 1);
        cloth = Vector3.Lerp(cloth, new Vector3(1f, 0.5f, 0.12f), 0.85f * rim * rim);
        Over(ref pixel, cloth, cover);
    }

    /// <summary>Lays the glow of the charred head where the flame feeds on it: a hot orange rim along its top.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="rise">How high the flame stands at this moment, from 0 to 1.</param>
    private static void Embers(ref Vector4 pixel, Vector2 p, float rise)
    {
        float distance = ((p - new Vector2(0.5f, 0.355f)) / new Vector2(0.115f, 0.04f)).Length();
        if (distance < 1 && p.Y > 0.33f && pixel.W > 0.5f)
            Over(ref pixel, new Vector3(1f, 0.48f, 0.08f), (0.35f + 0.25f * rise) * (1 - distance));
    }

    /// <summary>The number of tongues of flame that rise from the head.</summary>
    private const int TongueCount = 6;

    /// <summary>
    /// Lays a billowing flame: a bright, broad body wrapped round the pitch-soaked head, and from it several translucent
    /// sheets of flame (tongues) that twist upward, each with brighter folded edges, sway on their own and break into ragged,
    /// separate licks at the top, with faint soot wisps above.
    /// </summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    /// <param name="rise">How high the flame stands at this moment, from 0 to 1.</param>
    /// <param name="sway">How far the flame leans at this moment, from 0 (left) to 1 (right).</param>
    /// <param name="phase">Where in its loop the flame is, from 0 to 1.</param>
    private static void Flame(ref Vector4 pixel, Vector2 p, float edge, float rise, float sway, float phase)
    {
        // The flame starts low on the head, so it licks up its sides, and reaches almost to the top of the picture.
        const float baseY = 0.41f;
        float topY = 0.03f - (rise - 0.5f) * 0.05f;
        float t = (baseY - p.Y) / (baseY - topY);
        if (t < -0.04f || t > 1.12f || MathF.Abs(p.X - 0.5f) > 0.42f)
            return;

        float tc = Math.Clamp(t, 0, 1);
        float angle = MathHelper.TwoPi * phase;
        float turb = LoopingTurbulence(p.X * 11f, p.Y * 8f, phase, 3.5f);
        float detail = LoopingTurbulence(p.X * 23f + 4.1f, p.Y * 17f, phase, 5.5f);
        float lean = (sway - 0.5f) * 0.2f * tc * tc;
        float curl = (turb - 0.5f) * 0.08f * tc + (detail - 0.5f) * 0.03f * tc;

        // The body: a broad, hot bulb round the head that narrows quickly into the tongues.
        float bodyHalf = 0.17f * MathF.Pow(tc + 0.06f, 0.3f) * MathF.Pow(Math.Max(0, 1 - tc / 0.6f), 0.85f);
        float bodyDistance = MathF.Abs(p.X - 0.5f - lean * 0.4f - curl * 0.5f) / MathF.Max(bodyHalf, 0.002f);
        float body = bodyHalf > edge && bodyDistance < 1 ? 1 - bodyDistance * bodyDistance : 0;
        float heat = body * (0.6f - 0.25f * tc) * (0.75f + 0.5f * detail);
        float cover = body * 1.4f;

        // The tongues: each a sheet that starts in the body and twists up, its own width, height, wave and flicker.
        for (int index = 0; index < TongueCount; index++)
        {
            float a = Hash(index, 11), b = Hash(index, 23), c = Hash(index, 37), d = Hash(index, 53);
            int beat = 1 + index % 3;
            float flicker = 0.5f + 0.5f * MathF.Sin(angle * beat + d * MathHelper.TwoPi);
            float start = 0.04f + 0.22f * a;
            float length = (0.5f + 0.5f * b) * (0.8f + 0.35f * rise) * (0.82f + 0.18f * flicker);
            float s = (t - start) / length;
            if (s is < 0 or > 1)
                continue;

            float spread = (c - 0.5f) * 0.2f * (0.35f + s);
            float wave = 0.075f * s * MathF.Sin((1.2f + 1.3f * d) * MathHelper.TwoPi * s - angle * beat + a * MathHelper.TwoPi);
            float centre = 0.5f + lean + spread + wave + curl;
            float half = (0.085f + 0.06f * b) * MathF.Pow(1 - s, 0.7f) * MathF.Min(1, 0.35f + s / 0.12f);
            float distance = MathF.Abs(p.X - centre) / MathF.Max(half, 0.002f);
            // A tongue narrower than a pixel has burnt out.
            if (half < edge || distance >= 1.2f)
                continue;

            float sheet = distance < 1 ? 1 - distance * distance : 0;
            // A fold of the sheet seen edge on is brighter: a bright line just inside each edge.
            float fold = MathF.Exp(-MathF.Pow((distance - 0.78f) / 0.16f, 2));
            float strength = (1 - 0.45f * s) * (0.7f + 0.3f * flicker);
            heat += (sheet * 0.3f + fold * 0.28f) * strength;
            cover = MathF.Max(cover, (sheet * 1.5f + fold * 0.6f) * (1 - 0.4f * s * s));
        }

        // Higher up the flame tears apart into separate ragged licks.
        float tear = Math.Clamp(1.45f - 1.0f * tc + (turb * 0.6f + detail * 0.4f - 0.5f) * 2.2f * tc, 0, 1);
        heat *= tear;
        cover = Math.Clamp(cover * tear + (0.2f - bodyDistance) * edge * 6f * body, 0, 1);
        if (cover > 0.02f)
        {
            float glowing = Math.Clamp(heat, 0, 1);
            Vector3 color = BlackbodyFire(Math.Clamp(0.3f + glowing * 0.68f, 0, 1));
            Over(ref pixel, color, Math.Min(1, cover * (0.85f + 0.4f * glowing)));
        }

        // Faint dark soot wisps curling off the upper licks.
        if (t is > 0.55f and < 1.12f)
        {
            float smoke = MathF.Sin(MathHelper.Pi * Math.Clamp((t - 0.55f) / 0.57f, 0f, 1f)) * MathF.Max(0f, 1f - MathF.Abs(p.X - 0.5f - lean) / 0.25f);
            float wisp = Math.Clamp((detail - 0.5f) * 2.2f, 0f, 1f) * smoke;
            if (wisp > 0.01f && cover < 0.2f)
                Over(ref pixel, new Vector3(0.09f, 0.06f, 0.05f), wisp * 0.12f);
        }
    }

    /// <summary>Gives the colour of fire by its heat: deep crimson-red, fire orange, gold-yellow, then an incandescent white-yellow core.</summary>
    /// <param name="heat">The heat, from 0 to 1.</param>
    /// <returns>The colour.</returns>
    private static Vector3 BlackbodyFire(float heat)
    {
        if (heat > 0.76f)
            return Vector3.Lerp(new Vector3(1.0f, 0.84f, 0.34f), new Vector3(1.0f, 0.97f, 0.84f), (heat - 0.76f) / 0.24f);
        if (heat > 0.46f)
            return Vector3.Lerp(new Vector3(0.99f, 0.46f, 0.07f), new Vector3(1.0f, 0.84f, 0.34f), (heat - 0.46f) / 0.30f);
        if (heat > 0.18f)
            return Vector3.Lerp(new Vector3(0.84f, 0.17f, 0.02f), new Vector3(0.99f, 0.46f, 0.07f), (heat - 0.18f) / 0.28f);
        return Vector3.Lerp(new Vector3(0.42f, 0.06f, 0.01f), new Vector3(0.84f, 0.17f, 0.02f), heat / 0.18f);
    }

    /// <summary>Lays tiny glowing sparks drifting upward from the torch head on looping paths.</summary>
    /// <param name="pixel">The pixel, which the part is laid over.</param>
    /// <param name="p">The point, from 0 to 1 across and down the picture.</param>
    /// <param name="edge">The width of a pixel, for soft edges.</param>
    /// <param name="rise">How high the flame stands at this moment, from 0 to 1.</param>
    /// <param name="sway">How far the flame leans at this moment, from 0 (left) to 1 (right).</param>
    /// <param name="phase">Where in its loop the flame is, from 0 to 1.</param>
    private static void Sparks(ref Vector4 pixel, Vector2 p, float edge, float rise, float sway, float phase)
    {
        if (p.Y > 0.36f || p.Y < 0.03f)
            return;

        const int count = 6;
        for (int i = 0; i < count; i++)
        {
            float life = (phase + Hash(i, 19)) % 1f;
            float sy = 0.34f - life * (0.24f + 0.06f * rise);
            if (MathF.Abs(p.Y - sy) > 0.02f)
                continue;

            float side = (Hash(i, 43) - 0.5f) * 0.14f;
            float drift = MathF.Sin(life * MathHelper.TwoPi * 1.5f + Hash(i, 71) * 6.28f) * 0.018f;
            float sx = 0.5f + side + drift + (sway - 0.5f) * 0.16f * life * life;
            float dist = (p - new Vector2(sx, sy)).Length();
            float radius = 0.006f * (1f - 0.4f * life);
            float cover = Cover(dist - radius, edge * 1.2f) * (1f - life * life);
            if (cover > 0.01f)
            {
                Vector3 sparkCol = Vector3.Lerp(new Vector3(1.0f, 0.74f, 0.24f), new Vector3(1.0f, 0.30f, 0.04f), life);
                Over(ref pixel, sparkCol, cover * 0.92f);
            }
        }
    }
}
