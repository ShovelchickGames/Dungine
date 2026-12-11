// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// Shows the view turning between two facings. The view is drawn once facing the old way and once the new, each into a
/// picture, and the window shows the two swung round together, a column at a time, to the angle the turn has reached.
/// </summary>
internal sealed class DungeonTurnBlend : IDisposable
{
    /// <summary>The width in pixels of each strip of the swung pictures.</summary>
    private const int StripWidth = 2;

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private RenderTarget2D? _old, _new;
    private VertexPositionColorTexture[] _strip = [];

    /// <summary>Makes the blend.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    public DungeonTurnBlend(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { TextureEnabled = true, VertexColorEnabled = true, LightingEnabled = false };
    }

    /// <summary>Draws the two pictures. Do this before anything is drawn to the window in the frame.</summary>
    /// <param name="size">The view's size in pixels.</param>
    /// <param name="background">The colour behind the view.</param>
    /// <param name="drawOld">Draws the view as it faced before, into the area given.</param>
    /// <param name="drawNew">Draws the view as it faces now, into the area given.</param>
    public void Render(Point size, Color background, Action<Rectangle> drawOld, Action<Rectangle> drawNew)
    {
        Fit(ref _old, size);
        Fit(ref _new, size);
        var area = new Rectangle(Point.Zero, size);
        // Whatever the frame is being drawn to is put back afterwards.
        RenderTargetBinding[] previous = _device.GetRenderTargets();
        foreach ((RenderTarget2D target, Action<Rectangle> draw) in new[] { (_old!, drawOld), (_new!, drawNew) })
        {
            _device.SetRenderTarget(target);
            _device.Clear(background);
            draw(area);
        }

        _device.SetRenderTargets(previous);
    }

    /// <summary>Draws the turning view into the window, from the pictures last made by <see cref="Render"/>.</summary>
    /// <param name="area">Where the view goes in the window.</param>
    /// <param name="focal">The view's focal length in pixels.</param>
    /// <param name="radians">How far the view has turned, positive to the right.</param>
    public void Draw(Rectangle area, float focal, float radians)
    {
        if (_old is null || _new is null)
            return;

        int count = (area.Width + StripWidth - 1) / StripWidth;
        // The picture the left edge takes from, then the other from where the nearer one changes.
        bool firstIsNew = DungeonMotion.Column(0, area.Width, focal, radians).UseNew;
        int change = count + 1;
        for (int i = 1; i <= count; i++)
        {
            if (DungeonMotion.Column(Math.Min(i * StripWidth, area.Width), area.Width, focal, radians).UseNew != firstIsNew)
            {
                change = i;
                break;
            }
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _effect.Projection = Matrix.CreateOrthographicOffCenter(0, _device.Viewport.Width, _device.Viewport.Height, 0, 0, 1);
        DrawStrips(area, focal, radians, firstIsNew, 0, Math.Min(change, count));
        if (change <= count)
            DrawStrips(area, focal, radians, !firstIsNew, change, count);
    }

    /// <summary>Draws the strips from one column boundary to another, all from the same picture.</summary>
    /// <param name="area">The view's area on the screen.</param>
    /// <param name="focal">The view's focal length, in pixels.</param>
    /// <param name="radians">How far the turn has gone.</param>
    /// <param name="fromNew">Whether the strips come from the picture of the new way, rather than the old.</param>
    /// <param name="first">The first column boundary.</param>
    /// <param name="last">The last column boundary.</param>
    private void DrawStrips(Rectangle area, float focal, float radians, bool fromNew, int first, int last)
    {
        int boundaries = last - first + 1;
        // One boundary is no strip at all (the range is empty, as when the picture changes at the very last column).
        if (boundaries < 2)
            return;

        if (_strip.Length < boundaries * 2)
            _strip = new VertexPositionColorTexture[boundaries * 2];
        RenderTarget2D source = fromNew ? _new! : _old!;
        for (int i = 0; i < boundaries; i++)
        {
            float x = Math.Min((first + i) * StripWidth, area.Width);
            (_, float sourceX, float scale) = DungeonMotion.Column(x, area.Width, focal, radians, fromNew);
            float u = sourceX / area.Width;
            // Things seen at an angle to the picture are taller or shorter by the same amount all the way down a column.
            float top = 0.5f - 0.5f / scale, bottom = 0.5f + 0.5f / scale;
            _strip[2 * i] = new VertexPositionColorTexture(new Vector3(area.X + x, area.Y, 0), Color.White, new Vector2(u, top));
            _strip[2 * i + 1] = new VertexPositionColorTexture(new Vector3(area.X + x, area.Bottom, 0), Color.White, new Vector2(u, bottom));
        }

        _effect.Texture = source;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, _strip, 0, boundaries * 2 - 2);
        }
    }

    /// <summary>Makes a picture the size the view is now, replacing it if it is another size.</summary>
    /// <param name="target">The picture, or <see langword="null"/> for none yet.</param>
    /// <param name="size">The view's size.</param>
    private void Fit(ref RenderTarget2D? target, Point size)
    {
        if (target is not null && target.Width == size.X && target.Height == size.Y)
            return;

        target?.Dispose();
        target = new RenderTarget2D(_device, size.X, size.Y);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _old?.Dispose();
        _new?.Dispose();
        _effect.Dispose();
    }
}
