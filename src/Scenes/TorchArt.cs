// 261211_code
// 261211_documentation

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
    /// Paints the glow a torch throws on the wall round it: warm orange, brightest at a point a quarter of the way down
    /// the picture (where a torch's flame is on a wall) and fading to nothing half the picture's width away. It is
    /// drawn by adding it to the wall.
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
                float distance = (new Vector2((column + 0.5f) / size, (row + 0.5f) / size) - new Vector2(0.5f, 0.25f)).Length() / 0.5f;
                float strength = distance >= 1 ? 0 : MathF.Pow(1 - distance, 2) * 0.55f;
                pixels[row * size + column] = new Color(1f, 0.6f, 0.2f, strength);
            }
        }

        return pixels;
    }

    // Lays a colour with some cover over what is there, keeping the result straight-alpha.
    private static void Over(ref Vector4 below, Vector3 color, float cover)
    {
        cover = Math.Clamp(cover, 0, 1);
        if (cover <= 0)
            return;

        float alpha = cover + below.W * (1 - cover);
        Vector3 mixed = (color * cover + new Vector3(below.X, below.Y, below.Z) * below.W * (1 - cover)) / alpha;
        below = new Vector4(mixed, alpha);
    }

    // Adds emissive light (firelight or sparks) over what is there, keeping straight alpha.
    private static void AddLight(ref Vector4 below, Vector3 light, float cover)
    {
        cover = Math.Clamp(cover, 0, 1);
        if (cover <= 0)
            return;

        if (below.W <= 0.001f)
        {
            below = new Vector4(Vector3.Min(light, Vector3.One), cover);
            return;
        }

        float alpha = Math.Clamp(below.W + cover * (1f - below.W), 0, 1);
        Vector3 baseCol = new(below.X, below.Y, below.Z);
        Vector3 added = Vector3.Min(baseCol + light * cover, Vector3.One);
        below = new Vector4(added, alpha);
    }

    // The cover of a shape from its signed distance (negative inside), with an edge about a pixel wide.
    private static float Cover(float distance, float edge) => Math.Clamp(0.5f - distance / edge, 0, 1);

    private static float Box(Vector2 p, Vector2 centre, Vector2 half, float round)
    {
        Vector2 q = new(MathF.Abs(p.X - centre.X) - half.X + round, MathF.Abs(p.Y - centre.Y) - half.Y + round);
        return Vector2.Max(q, Vector2.Zero).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - round;
    }

    private static float Ellipse(Vector2 p, Vector2 centre, Vector2 radius) =>
        (((p - centre) / radius).Length() - 1) * MathF.Min(radius.X, radius.Y);

    // A steady scatter of numbers from 0 to 1 for a pair of whole numbers, for grain, pitting, and noise.
    private static float Hash(int a, int b)
    {
        uint h = (uint)(a * 374761393 + b * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
    }

    // Smooth 2D value noise in [0, 1].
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

    // Three-octave fractal Brownian motion in [0, 1].
    private static float Fbm(float x, float y) =>
        0.56f * Noise2D(x, y)
        + 0.29f * Noise2D(x * 2.03f + 17.3f, y * 2.03f + 9.1f)
        + 0.15f * Noise2D(x * 4.11f + 31.7f, y * 4.11f + 23.4f);

    // Seamlessly looping upward-advected turbulence over phase in [0, 1).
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

    // Adds pulsing ember glow in charred crevices and warm firelight bounce onto the fixture texture.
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

    // The soft light the flame throws on the wall around it.
    private static void Glow(ref Vector4 pixel, Vector2 p, float rise)
    {
        float distance = (p - new Vector2(0.5f, 0.21f)).Length() / 0.5f;
        if (distance < 1)
            Over(ref pixel, new Vector3(1f, 0.56f, 0.16f), (0.28f + 0.18f * rise) * MathF.Pow(1 - distance, 2.1f));
    }

    // The iron plate on the wall at the foot, with two rivets.
    private static void Plate(ref Vector4 pixel, Vector2 p, float edge)
    {
        float plate = Box(p, new Vector2(0.5f, 0.93f), new Vector2(0.21f, 0.05f), 0.025f);
        float shade = 0.75f + 0.25f * (1 - Math.Clamp((p.Y - 0.88f) / 0.1f, 0, 1));
        Over(ref pixel, new Vector3(0.2f, 0.2f, 0.23f) * shade + new Vector3(0.05f) * (1 - Math.Clamp(plate / -0.03f, 0, 1)), Cover(plate, edge));
        foreach (float x in new[] { 0.35f, 0.65f })
        {
            float rivet = (p - new Vector2(x, 0.93f)).Length() - 0.02f;
            Over(ref pixel, new Vector3(0.52f, 0.52f, 0.56f), Cover(rivet, edge));
        }
    }

    // The wooden handle, a little wider at its foot, shaded across and grained along it.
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

    // Two iron bands round the handle.
    private static void Bands(ref Vector4 pixel, Vector2 p, float edge)
    {
        foreach (float y in new[] { 0.60f, 0.77f })
        {
            float half = 0.048f + 0.018f * (y - 0.40f) / 0.52f + 0.022f;
            float band = Box(p, new Vector2(0.5f, y), new Vector2(half, 0.02f), 0.008f);
            float across = (p.X - 0.5f) / half;
            Vector3 iron = new Vector3(0.2f, 0.2f, 0.23f) + new Vector3(0.3f) * MathF.Exp(-MathF.Pow(across + 0.45f, 2) * 14);
            Over(ref pixel, iron, Cover(band, edge));
        }
    }

    // The head: cloth soaked in pitch, bound in bands, glowing at the rim where the flame feeds on it.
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

    // The charred head glows where the flame feeds on it: a hot orange rim along its top.
    private static void Embers(ref Vector4 pixel, Vector2 p, float rise)
    {
        float distance = ((p - new Vector2(0.5f, 0.355f)) / new Vector2(0.115f, 0.04f)).Length();
        if (distance < 1 && p.Y > 0.33f && pixel.W > 0.5f)
            Over(ref pixel, new Vector3(1f, 0.48f, 0.08f), (0.35f + 0.25f * rise) * (1 - distance));
    }

    // A turbulent, blackbody-shaded flame with organic licking tongues and faint soot wisps above the tip.
    private static void Flame(ref Vector4 pixel, Vector2 p, float edge, float rise, float sway, float phase)
    {
        const float baseY = 0.37f;
        float tipY = 0.045f - (rise - 0.5f) * 0.085f;
        float t = (baseY - p.Y) / (baseY - tipY);
        if (t < -0.02f || t > 1.18f)
            return;

        // Multi-scale advected turbulence: calm near the wick, vigorous curl toward the tip.
        float turb = LoopingTurbulence(p.X * 14f, p.Y * 10f, phase, 4.0f);
        float detail = LoopingTurbulence(p.X * 26f + 4.1f, p.Y * 20f, phase, 6.0f);
        float swayShift = (sway - 0.5f) * 0.22f * MathF.Pow(Math.Clamp(t, 0, 1.15f), 1.7f);
        float curl = (turb - 0.5f) * (0.04f + 0.13f * Math.Clamp(t, 0, 1.1f))
            + (detail - 0.5f) * 0.045f * Math.Clamp(t, 0, 1f);
        float centre = 0.5f + swayShift + curl;

        // Natural buoyant plume envelope: swells just above the cloth head, then tapers into licking tongues.
        float tc = Math.Clamp(t, 0, 1);
        float widthScale = 1.08f - 0.20f * rise;
        float half = 0.094f * widthScale * MathF.Pow(tc + 0.06f, 0.26f) * MathF.Pow(1.03f - tc, 0.72f);
        float dx = MathF.Abs(p.X - centre) / MathF.Max(half, 0.002f);

        // Temperature field: hot laminar core at the base, breaking into turbulent flamelets higher up.
        float coreShape = MathF.Max(0f, 1f - dx * dx);
        float heightCool = MathF.Pow(1f - Math.Clamp(t, 0, 1f), 0.75f);
        float breakup = (turb * 0.65f + detail * 0.35f - 0.45f) * (0.35f + 0.95f * tc);
        float temp = coreShape * (0.58f + 0.52f * heightCool) + breakup * (1f - 0.45f * dx);

        // Keep the lower base softly blended onto the charred head.
        float baseFade = Math.Clamp((t + 0.02f) / 0.10f, 0f, 1f);
        temp *= baseFade;

        if (t <= 1.03f && temp > 0.14f)
        {
            float density = Math.Clamp((temp - 0.14f) / 0.36f, 0f, 1f);
            // Smooth edge anti-aliasing.
            density = Math.Clamp(density + (0.28f - dx) * edge * 10f, 0f, 1f);
            Vector3 color = BlackbodyFire(Math.Clamp((temp - 0.14f) / 0.86f, 0f, 1f));
            float alpha = Math.Clamp(density * (0.78f + 0.22f * heightCool), 0f, 1f);
            if (temp > 0.52f)
                alpha = 1f;
            Over(ref pixel, color, alpha);
        }

        // Faint dark soot/smoke wisps curling off the upper flame tips.
        if (t is > 0.48f and < 1.18f && dx < 1.35f)
        {
            float smokeEnv = MathF.Sin(MathHelper.Pi * Math.Clamp((t - 0.48f) / 0.70f, 0f, 1f))
                * MathF.Max(0f, 1f - dx / 1.35f);
            float wisp = Math.Clamp((detail - 0.42f) * 2.1f, 0f, 1f) * smokeEnv;
            if (wisp > 0.01f && temp < 0.32f)
                Over(ref pixel, new Vector3(0.10f, 0.07f, 0.06f), wisp * 0.16f);
        }
    }

    // Blackbody fire ramp: deep crimson-red -> fire orange -> gold-yellow -> incandescent white-yellow core.
    private static Vector3 BlackbodyFire(float heat)
    {
        if (heat > 0.78f)
            return Vector3.Lerp(new Vector3(1.0f, 0.84f, 0.34f), new Vector3(1.0f, 0.97f, 0.84f), (heat - 0.78f) / 0.22f);
        if (heat > 0.48f)
            return Vector3.Lerp(new Vector3(0.99f, 0.46f, 0.07f), new Vector3(1.0f, 0.84f, 0.34f), (heat - 0.48f) / 0.30f);
        if (heat > 0.20f)
            return Vector3.Lerp(new Vector3(0.84f, 0.17f, 0.02f), new Vector3(0.99f, 0.46f, 0.07f), (heat - 0.20f) / 0.28f);
        return Vector3.Lerp(new Vector3(0.38f, 0.05f, 0.01f), new Vector3(0.84f, 0.17f, 0.02f), heat / 0.20f);
    }

    // Tiny glowing embers/sparks drifting upward from the torch head on looping paths.
    private static void Sparks(ref Vector4 pixel, Vector2 p, float edge, float rise, float sway, float phase)
    {
        if (p.Y > 0.36f || p.Y < 0.02f)
            return;

        const int count = 7;
        for (int i = 0; i < count; i++)
        {
            float life = (phase + Hash(i, 19)) % 1f;
            float sy = 0.35f - life * (0.25f + 0.08f * rise);
            if (MathF.Abs(p.Y - sy) > 0.02f)
                continue;

            float side = (Hash(i, 43) - 0.5f) * 0.16f;
            float drift = MathF.Sin(life * MathHelper.TwoPi * 1.5f + Hash(i, 71) * 6.28f) * 0.022f;
            float sx = 0.5f + side + drift + (sway - 0.5f) * 0.16f * life * life;
            float dist = (p - new Vector2(sx, sy)).Length();
            float radius = 0.008f * (1f - 0.45f * life);
            float cover = Cover(dist - radius, edge * 1.4f) * (1f - life * life);
            if (cover > 0.01f)
            {
                Vector3 sparkCol = Vector3.Lerp(new Vector3(1.0f, 0.82f, 0.34f), new Vector3(1.0f, 0.36f, 0.05f), life);
                AddLight(ref pixel, sparkCol, cover * 0.9f);
            }
        }
    }
}
