// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Animates chimney smoke, well mist, and the temple bell.</summary>
internal sealed class TownAtmosphere : IDisposable
{
    private const int PuffsPerChimney = 18;
    private readonly RasterizerState _clip = new() { ScissorTestEnable = true };
    private readonly Texture2D _smoke;
    private readonly Texture2D? _mist;
    private readonly TownChimney[] _chimneys;
    private readonly int[] _order;
    private readonly Texture2D? _bell;
    private readonly Texture2D? _alcove;
    private readonly Rectangle _bellArea;
    private readonly TownWellMist? _well;
    private double _mistElapsed;
    private int _active;
    private double _elapsed;

    /// <summary>Builds a smoke texture and, when configured, separates the bell from its alcove.</summary>
    /// <param name="art">The unlit town artwork.</param>
    /// <param name="chimneys">The chimney flue locations.</param>
    /// <param name="bell">The bell's artwork bounds.</param>
    /// <param name="well">The optional origin and ground level for the well mist.</param>
    public TownAtmosphere(Texture2D art, TownChimney[] chimneys, ButtonBox? bell, TownWellMist? well)
    {
        if (well is not null && (!art.Bounds.Contains(well.X, well.Y) ||
            !art.Bounds.Contains(well.X, well.GroundY) || well.GroundY <= well.Y))
            throw new InvalidDataException($"{TownSettings.File}: wellMist must start above its ground position inside the artwork.");

        _well = well;
        _chimneys = chimneys;
        _order = Enumerable.Range(0, chimneys.Length).ToArray();
        const int size = 48;
        _smoke = new Texture2D(art.GraphicsDevice, size, size);
        var haze = new Color[size * size];
        for (int i = 0; i < haze.Length; i++)
        {
            float x = (i % size + 0.5f) * 2 / size - 1;
            float y = (i / size + 0.5f) * 2 / size - 1;
            float cloud = 1 - MathF.Sqrt(x * x + y * y);
            float variation = 0.82f + MathF.Sin(x * 9 + y * 7) * 0.13f;
            haze[i] = Color.White * (MathF.Max(0, cloud) * variation);
        }
        _smoke.SetData(haze);
        if (well is not null)
            _mist = CreateMistTexture(art.GraphicsDevice);

        if (bell is null)
            return;

        _bellArea = bell.Bounds;
        if (_bellArea.Width <= 0 || _bellArea.Height <= 0 || !art.Bounds.Contains(_bellArea))
            throw new InvalidDataException($"{TownSettings.File}: bell must fit inside the town artwork.");

        var original = new Color[_bellArea.Width * _bellArea.Height];
        art.GetData(0, _bellArea, original, 0, original.Length);
        var silhouette = new Color[original.Length];
        var alcove = new Color[original.Length];
        for (int y = 0; y < _bellArea.Height; y++)
        {
            for (int x = 0; x < _bellArea.Width; x++)
            {
                float down = (y + 0.5f) / _bellArea.Height;
                float across = MathF.Abs((x + 0.5f) * 2 / _bellArea.Width - 1);
                float width = 0.24f + down * 0.88f;
                float edge = MathHelper.Clamp((width - across) * 8, 0, 1);
                int i = y * _bellArea.Width + x;
                silhouette[i] = original[i] * edge;
                alcove[i] = new Color(43, 38, 30) * edge;
            }
        }

        _bell = new Texture2D(art.GraphicsDevice, _bellArea.Width, _bellArea.Height);
        _bell.SetData(silhouette);
        _alcove = new Texture2D(art.GraphicsDevice, _bellArea.Width, _bellArea.Height);
        _alcove.SetData(alcove);
    }

    /// <summary>Builds a soft, irregular cloud silhouette for the well's rolling vapor.</summary>
    /// <param name="device">The graphics device.</param>
    /// <returns>The texture.</returns>
    private static Texture2D CreateMistTexture(GraphicsDevice device)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = (i % size + 0.5f) * 2 / size - 1;
            float y = (i / size + 0.5f) * 2 / size - 1;
            float radial = MathF.Sqrt(x * x + y * y);
            float angle = MathF.Atan2(y, x);
            float edge = 0.82f + 0.10f * MathF.Sin(angle * 5) + 0.06f * MathF.Cos(angle * 3);
            float falloff = 1 - MathHelper.SmoothStep(0, 1, Math.Clamp((radial - 0.13f) / (edge - 0.13f), 0, 1));
            float body = 0.81f + 0.19f * MathF.Sin(7 * x + 5 * y) * MathF.Cos(6 * y - 4 * x);
            pixels[i] = Color.White * (falloff * body);
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Restarts the smoke animation and selects which chimneys smoke for the new time of day.</summary>
    /// <param name="lighting">The new time of day.</param>
    /// <param name="season">The current town season.</param>
    public void Enter(TownLighting lighting, TownSeason season)
    {
        _elapsed = 0;
        Random.Shared.Shuffle(_order);
        TownSmokeMode smoke = season switch
        {
            TownSeason.Summer => TownSmokeMode.None,
            TownSeason.Winter => TownSmokeMode.All,
            _ => lighting.Smoke
        };
        _active = smoke switch
        {
            TownSmokeMode.Half => _chimneys.Length / 2,
            TownSmokeMode.Few => Math.Min(2, _chimneys.Length / 3),
            TownSmokeMode.All => _chimneys.Length,
            _ => 0
        };
    }

    /// <summary>Reports whether the selected chimney is emitting smoke.</summary>
    /// <param name="chimney">The chimney's zero-based configuration index.</param>
    /// <returns>Whether its fire is burning.</returns>
    public bool IsSmoking(int chimney) => _order.AsSpan(0, _active).Contains(chimney);

    /// <summary>Advances the smoke and mist animations.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    public void Update(TimeSpan elapsed)
    {
        _elapsed += elapsed.TotalSeconds;
        _mistElapsed += elapsed.TotalSeconds;
    }

    /// <summary>Draws the active chimney plumes, well mist and bell swing.</summary>
    /// <param name="sprites">The town sprite batch, closed on entry.</param>
    /// <param name="area">The displayed artwork bounds.</param>
    /// <param name="artSize">The original artwork size.</param>
    /// <param name="lighting">The current time-of-day settings.</param>
    /// <param name="wind">How far the smoke bends downwind.</param>
    /// <param name="chimeAge">Seconds since the latest bell strike.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, TownLighting lighting, float wind, double chimeAge)
    {
        GraphicsDevice device = _smoke.GraphicsDevice;
        Rectangle previousScissor = device.ScissorRectangle;
        RasterizerState previousRasterizer = device.RasterizerState;
        Viewport view = device.Viewport;
        var scissor = new Rectangle(area.X + view.X, area.Y + view.Y, area.Width, area.Height);
        device.ScissorRectangle = Rectangle.Intersect(view.Bounds, scissor);
        sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clip);

        var scale = new Vector2(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        Vector2 origin = area.Location.ToVector2();
        var center = new Vector2(_smoke.Width / 2f);
        var color = Color.Lerp(new Color(188, 188, 184), lighting.Tint, 0.30f);
        for (int i = 0; i < _active; i++)
        {
            TownChimney chimney = _chimneys[_order[i]];
            for (int puff = PuffsPerChimney - 1; puff >= 0; puff--)
            {
                double time = _elapsed / 5.1 + (double)puff / PuffsPerChimney + chimney.X * 0.013;
                float age = (float)(time - Math.Floor(time));
                float gust = (float)Math.Sin(_elapsed * 1.7 + age * 4 + chimney.X);
                float drift = (13 + wind * (119 + gust * 26)) * age * age;
                var point = new Vector2(chimney.X + drift + gust * age * 12, chimney.Y - age * (101 - wind * 34));
                float width = 10 + age * (39 + gust * 8);
                float birth = MathHelper.Clamp(age * 16, 0, 1);
                float fade = 1 - MathHelper.SmoothStep(0, 1, (age - 0.5f) * 2);
                float opacity = birth * fade * (0.47f - age * 0.17f);
                sprites.Draw(_smoke, origin + point * scale, null, color * opacity, 0, center,
                    scale * (width / _smoke.Width), SpriteEffects.None, 0);
            }
        }

        if (chimeAge < 3.6 && _bell is { } bell && _alcove is { } alcove)
        {
            Vector2 corner = origin + _bellArea.Location.ToVector2() * scale;
            var pivot = new Vector2(bell.Width / 2f, 2);
            float ageOfChime = (float)chimeAge;
            float angle = MathF.Sin(ageOfChime * 8.5f) * (1 - ageOfChime / 3.6f) * 0.36f;
            sprites.Draw(alcove, corner, null, lighting.Tint, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
            sprites.Draw(bell, corner + pivot * scale, null, lighting.Tint, angle, pivot, scale, SpriteEffects.None, 0);
        }

        if (_well is { } well)
            DrawMist(sprites, origin, scale, well, wind, glow: 0);

        sprites.End();
        if (_well is { } glowingWell && lighting.MistGlow > 0)
        {
            sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clip, blendState: BlendState.Additive);
            DrawMist(sprites, origin, scale, glowingWell, wind, MathHelper.Clamp(lighting.MistGlow, 0, 1));
            sprites.End();
        }

        device.RasterizerState = previousRasterizer;
        device.ScissorRectangle = previousScissor;
    }

    /// <summary>Draws wisps that fall over the well rim, spread across the stones, and evaporate.</summary>
    /// <param name="sprites">The open mist batch.</param>
    /// <param name="origin">The viewport location of the artwork.</param>
    /// <param name="scale">The artwork-to-viewport scale.</param>
    /// <param name="well">The well opening and ground position.</param>
    /// <param name="wind">The wind strength.</param>
    /// <param name="glow">Zero draws visible mist; positive values draw its additive light.</param>
    private void DrawMist(SpriteBatch sprites, Vector2 origin, Vector2 scale, TownWellMist well, float wind, float glow)
    {
        if (_mist is not { } mist)
            return;

        const int directions = 14;
        const int wispsPerDirection = 11;
        const double flowDuration = 6.7;
        var center = new Vector2(mist.Width * 0.5f);
        Color shadow = well.Shadow ?? new Color(40, 25, 48);
        Color vapor = well.Vapor ?? new Color(118, 80, 135);
        Color accent = well.Accent ?? new Color(182, 216, 83);

        if (glow == 0)
        {
            var ground = new Vector2(well.X + wind * 19, well.GroundY);
            sprites.Draw(mist, origin + ground * scale, null, Color.Lerp(shadow, vapor, 0.36f) * 0.41f, 0, center,
                scale * new Vector2(245 + wind * 30, 82) / mist.Width, SpriteEffects.None, 0);
        }

        // The plume boils up, falls across the front of the well and stretches into narrow curls over the stones.
        for (int direction = 0; direction < directions; direction++)
        {
            float angle = MathF.PI + MathF.Tau * direction / directions;
            for (int layer = wispsPerDirection - 1; layer >= 0; layer--)
            {
                int i = direction * wispsPerDirection + layer;
                bool green = direction % 4 == 1 || (direction % 4 == 3 && layer % 2 == 0);
                if (glow > 0 && !green)
                    continue;

                double time = _mistElapsed / flowDuration + (layer + direction * 0.381966) / wispsPerDirection;
                float age = (float)(time - Math.Floor(time));
                float rise = MathF.Sin(MathF.PI * Math.Clamp(age / 0.34f, 0, 1));
                float fall = MathHelper.SmoothStep(0, 1, Math.Clamp((age - 0.14f) / 0.33f, 0, 1));
                float spread = MathHelper.SmoothStep(0, 1, Math.Clamp((age - 0.34f) / 0.66f, 0, 1));
                float curl = angle + spread * (direction % 2 == 0 ? 0.54f : -0.36f);
                float radius = 6 + fall * 22 + spread * (42 + direction % 5 * 14);
                float sway = MathF.Sin(age * 8 + direction * 1.6f) * (3 + spread * 7);
                float depth = MathF.Sin(curl);
                var point = new Vector2(well.X + MathF.Cos(curl) * radius + sway + wind * age * age * 42,
                    MathHelper.Lerp(well.Y, well.GroundY - 2, fall) - rise * (9 + i % 7) + depth * radius * 0.34f);
                float opacity = MathHelper.SmoothStep(0, 1, Math.Clamp(age / 0.09f, 0, 1))
                    * (1 - MathHelper.SmoothStep(0, 1, Math.Clamp((age - 0.61f) / 0.39f, 0, 1)));
                float width = MathHelper.Lerp(40 + i % 9, 82 + direction % 5 * 8, spread);
                float height = MathHelper.Lerp(33 + rise * 6, 15 + i % 7, fall);
                float rotation = -depth * (0.12f + spread * 0.16f);
                Vector2 size = scale * new Vector2(width, height) / mist.Width;
                Vector2 position = origin + point * scale;
                if (glow == 0)
                {
                    sprites.Draw(mist, position, null, Color.Lerp(shadow, vapor, 0.48f + rise * 0.34f) * (opacity * 0.39f),
                        rotation, center, size, SpriteEffects.None, 0);
                    if (green)
                        sprites.Draw(mist, position, null, accent * (opacity * 0.31f), rotation, center,
                            size * new Vector2(0.76f, 0.44f), SpriteEffects.None, 0);
                }
                else
                {
                    var light = new Color(accent.R, accent.G, accent.B, (byte)(255 * opacity * glow * 0.17f));
                    sprites.Draw(mist, position, null, light, rotation, center,
                        size * new Vector2(0.94f, 0.64f), SpriteEffects.None, 0);
                }
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _clip.Dispose();
        _alcove?.Dispose();
        _bell?.Dispose();
        _mist?.Dispose();
        _smoke.Dispose();
    }
}
