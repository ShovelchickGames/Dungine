// 261212_code
// 261212_documentation

using Dungine.Data;
using Dungine.Particles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// The particles that every torch gives off, such as the tongues of flame that lick off its tip and the cinders that rise
/// from it: the effects named by <c>torchParticles</c> in the view's settings, drawn in that order. Each torch has its own
/// <see cref="ParticleEmitter"/> for each effect, made the first time the torch is seen, and its particles are drawn in the
/// view right after the torch's flame, so nearer walls hide them as they hide the torch.
/// </summary>
internal sealed partial class DungeonScene
{
    /// <summary>The width and height in pixels of the picture each particle is drawn with.</summary>
    private const int ParticleDotSize = 32;

    // The effects, in drawing order, and the picture of one particle, which is null where the settings name no effects.
    private ParticleEffect[] _torchEffects = [];
    private Texture2D? _particleDot;
    // Each torch's emitter for each effect on this floor, by the effect's place in the list and the torch's seed (DungeonFloor.TorchSeed).
    private readonly Dictionary<(int Effect, int Seed), ParticleEmitter> _torchEmitters = [];

    /// <summary>Reads the torches' particle effects, if the settings name any, and paints the picture they are drawn with.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <exception cref="InvalidDataException">An effect's file is not valid.</exception>
    private void StartTorchParticles(GameData data)
    {
        if (_settings.View.TorchParticles is not { Length: > 0 } files)
            return;

        _torchEffects = [.. files.Select(file => data.Load<ParticleEffect>(file).Validate(file))];
        _particleDot = new Texture2D(_device, ParticleDotSize, ParticleDotSize);
        _particleDot.SetData(ParticleArt.PaintDot(ParticleDotSize));
    }

    /// <summary>Moves every torch's particles on; called as the style's frame advances, so they change as often as the flames do.</summary>
    /// <param name="seconds">How far the style's frame time moved on.</param>
    private void AdvanceTorchParticles(double seconds)
    {
        foreach (ParticleEmitter emitter in _torchEmitters.Values)
            emitter.Advance(seconds);
    }

    /// <summary>Gives one torch's emitter for one effect, starting it (already burning) the first time the torch is seen.</summary>
    /// <param name="effect">The effect's place in <see cref="_torchEffects"/>.</param>
    /// <param name="seed">The torch's seed; in the synchronized style every torch shares the particles of seed 0.</param>
    /// <returns>The emitter.</returns>
    private ParticleEmitter TorchEmitter(int effect, int seed)
    {
        if (_style.SyncTorches)
            seed = 0;
        if (!_torchEmitters.TryGetValue((effect, seed), out ParticleEmitter? emitter))
        {
            // Each effect takes its own run of chance, so its particles do not move with another's.
            emitter = new ParticleEmitter(_torchEffects[effect], seed * 31 + effect);
            emitter.Prewarm();
            _torchEmitters[(effect, seed)] = emitter;
        }

        return emitter;
    }

    /// <summary>
    /// Adds a torch's particles to the view as small glowing squares, placed by the four corners of the torch's picture so
    /// they lean and shrink with it, at the torch's depth so they fade into the fog with it.
    /// </summary>
    /// <param name="vertices">The view's triangles, to which the particles are added.</param>
    /// <param name="torch">The torch's face, whose corners run from its picture's top left round to its bottom left.</param>
    /// <param name="depth">How far away the torch is, for the fog.</param>
    private void AddTorchParticles(List<VertexPositionColorTexture> vertices, DungeonFace torch, float depth)
    {
        for (int index = 0; index < _torchEffects.Length; index++)
        {
            ParticleEffect effect = _torchEffects[index];
            ParticleEmitter emitter = TorchEmitter(index, torch.TorchSeed);
            ReadOnlySpan<Particle> particles = emitter.Particles;
            if (particles.IsEmpty)
                continue;

            Vector2[] corners = torch.Corners;
            Vector2 top = Vector2.Lerp(corners[0], corners[1], effect.OriginX);
            Vector2 bottom = Vector2.Lerp(corners[3], corners[2], effect.OriginX);
            Vector2 origin = Vector2.Lerp(top, bottom, effect.OriginY);
            // The picture's whole width and height on the screen, where the particles start.
            Vector2 across = Vector2.Lerp(corners[1] - corners[0], corners[2] - corners[3], effect.OriginY);
            Vector2 down = bottom - top;
            float height = down.Length();
            AddToBatch(_particleDot, vertices.Count, particles.Length * QuadTriangles.Length);
            foreach (ref readonly Particle particle in particles)
            {
                Vector2 centre = origin + across * particle.Position.X + down * particle.Position.Y;
                float half = emitter.SizeOf(particle) * height / 2, tall = half * effect.Stretch;
                Color color = emitter.ColorOf(particle);
                foreach (int corner in QuadTriangles)
                {
                    bool left = corner is 0 or 3, upper = corner < 2;
                    var at = new Vector2(centre.X + (left ? -half : half), centre.Y + (upper ? -tall : tall));
                    vertices.Add(new VertexPositionColorTexture(new Vector3(at * depth, -depth), color, new Vector2(left ? 0 : 1, upper ? 0 : 1)));
                }
            }
        }
    }
}
