// 261212_code
// 261212_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;

namespace Dungine.Particles;

/// <summary>One live particle, in the space of the thing it comes from (see <see cref="ParticleEffect"/>).</summary>
/// <param name="Position">Where it is, from the effect's origin: across in parts of the width, down in parts of the height.</param>
/// <param name="Velocity">How fast it moves each second, in the same parts.</param>
/// <param name="AgeSeconds">How long it has lived.</param>
/// <param name="LifeSeconds">How long it lives in all.</param>
/// <param name="WobblePhase">Where in its side-to-side wobble it started, in radians, so no two wobble together.</param>
internal record struct Particle(Vector2 Position, Vector2 Velocity, float AgeSeconds, float LifeSeconds, float WobblePhase)
{
    /// <summary>How far through its life it is, from 0 (just made) to 1 (about to die).</summary>
    public readonly float LifeFraction => AgeSeconds / LifeSeconds;
}

/// <summary>
/// Makes, moves and ends the particles of one <see cref="ParticleEffect"/>, from numbers alone so it needs no graphics
/// device. Its particles live in one array made once, at the effect's most, and a dead particle's place is taken by the
/// last live one, so running it makes no garbage. It moves in fixed steps of <see cref="StepSeconds"/> whatever the frame
/// rate, so the same seed gives the same particles in every graphics style; a style with a slow frame rate simply sees
/// them less often.
/// </summary>
internal sealed class ParticleEmitter
{
    /// <summary>How long one step of the movement is: a sixtieth of a second.</summary>
    public const float StepSeconds = 1f / 60;

    private readonly ParticleEffect _effect;
    private readonly Vector4[] _colors;
    private readonly Particle[] _particles;
    private int _count;
    private uint _random;
    private double _pendingSeconds;
    private float _emitOwed;

    /// <summary>Starts an emitter with no particles.</summary>
    /// <param name="effect">How its particles look and move; it should have been checked with <see cref="ParticleEffect.Validate"/>.</param>
    /// <param name="seed">Picks its own run of chance, so emitters with different seeds do not move together.</param>
    public ParticleEmitter(ParticleEffect effect, int seed)
    {
        _effect = effect;
        _colors = [.. effect.Colors.Select(color => color.ToVector4())];
        _particles = new Particle[effect.MaxParticles];
        // A seed of 0 would stay 0 for ever, so every seed is mixed into a number that is not.
        _random = (uint)seed * 2654435761u ^ 0x9E3779B9u;
        if (_random == 0)
            _random = 1;
    }

    /// <summary>The particles alive now, oldest first until one dies; read them to draw them.</summary>
    public ReadOnlySpan<Particle> Particles => _particles.AsSpan(0, _count);

    /// <summary>Moves the particles on by some time, in steps of <see cref="StepSeconds"/>; what is left over waits for the next call.</summary>
    /// <param name="seconds">The time since the last call; a negative time does nothing.</param>
    public void Advance(double seconds)
    {
        if (seconds <= 0)
            return;

        // After a long pause only the last lifetime matters: every particle older than that would be dead anyway.
        _pendingSeconds = Math.Min(_pendingSeconds + seconds, _effect.MaxLifeSeconds + StepSeconds);
        while (_pendingSeconds >= StepSeconds)
        {
            Step(StepSeconds);
            _pendingSeconds -= StepSeconds;
        }
    }

    /// <summary>Runs the emitter for one whole lifetime, so it starts as if it had been running all along rather than empty.</summary>
    public void Prewarm() => Advance(_effect.MaxLifeSeconds);

    /// <summary>Gives a particle's colour now, from its place in <see cref="ParticleEffect.Colors"/> and its fades.</summary>
    /// <param name="particle">The particle.</param>
    /// <returns>Its colour, with straight (not premultiplied) alpha.</returns>
    public Color ColorOf(in Particle particle)
    {
        float life = Math.Clamp(particle.LifeFraction, 0, 1);
        float place = life * (_colors.Length - 1);
        int first = Math.Min((int)place, _colors.Length - 1);
        int second = Math.Min(first + 1, _colors.Length - 1);
        Vector4 color = Vector4.Lerp(_colors[first], _colors[second], place - first);
        float fadeIn = _effect.FadeInFraction > 0 ? Math.Min(1, life / _effect.FadeInFraction) : 1;
        float fadeOut = _effect.FadeOutFraction > 0 ? Math.Min(1, (1 - life) / _effect.FadeOutFraction) : 1;
        color.W *= fadeIn * fadeOut;
        return new Color(color);
    }

    /// <summary>Gives a particle's width and height now, growing or shrinking from the start size to the end size.</summary>
    /// <param name="particle">The particle.</param>
    /// <returns>Its size, in parts of the thing's height.</returns>
    public float SizeOf(in Particle particle) =>
        MathHelper.Lerp(_effect.StartSize, _effect.EndSize, Math.Clamp(particle.LifeFraction, 0, 1));

    /// <summary>Ends every particle at once.</summary>
    public void Clear()
    {
        _count = 0;
        _emitOwed = 0;
        _pendingSeconds = 0;
    }

    /// <summary>Makes the particles due in one step, then moves every live one and ends those whose time is up.</summary>
    /// <param name="seconds">The step's length.</param>
    private void Step(float seconds)
    {
        _emitOwed += _effect.ParticlesPerSecond * seconds;
        while (_emitOwed >= 1)
        {
            Spawn(1);
            _emitOwed -= 1;
        }

        if (_effect.BurstsPerSecond > 0 && NextFraction() < _effect.BurstsPerSecond * seconds)
        {
            int burst = _effect.MinBurstCount + (int)(NextFraction() * (_effect.MaxBurstCount - _effect.MinBurstCount + 1));
            for (int index = 0; index < burst; index++)
                Spawn(_effect.BurstSpeedScale);
        }

        float keep = 1 - _effect.Drag * seconds;
        var acceleration = new Vector2(_effect.AccelerationX, _effect.AccelerationY);
        float wobbleRadiansPerSecond = MathHelper.TwoPi * _effect.WobbleHertz;
        int live = 0;
        while (live < _count)
        {
            ref Particle particle = ref _particles[live];
            particle.AgeSeconds += seconds;
            if (particle.AgeSeconds >= particle.LifeSeconds)
            {
                // The last live particle takes the dead one's place, which is looked at again.
                particle = _particles[--_count];
                continue;
            }

            float wobble = _effect.WobbleAcceleration * MathF.Sin(particle.WobblePhase + particle.AgeSeconds * wobbleRadiansPerSecond);
            particle.Velocity = (particle.Velocity + (acceleration + new Vector2(wobble, 0)) * seconds) * keep;
            particle.Position += particle.Velocity * seconds;
            live++;
        }
    }

    /// <summary>Makes one particle at the origin, unless the effect already has as many as it may.</summary>
    /// <param name="speedScale">How much faster than usual it starts.</param>
    private void Spawn(float speedScale)
    {
        if (_count == _particles.Length)
            return;

        var position = new Vector2((NextFraction() * 2 - 1) * _effect.SpreadX, (NextFraction() * 2 - 1) * _effect.SpreadY);
        var velocity = new Vector2(
            MathHelper.Lerp(_effect.MinVelocityX, _effect.MaxVelocityX, NextFraction()),
            MathHelper.Lerp(_effect.MinVelocityY, _effect.MaxVelocityY, NextFraction())) * speedScale;
        float life = MathHelper.Lerp(_effect.MinLifeSeconds, _effect.MaxLifeSeconds, NextFraction());
        _particles[_count++] = new Particle(position, velocity, 0, life, NextFraction() * MathHelper.TwoPi);
    }

    /// <summary>Gives the next number of the emitter's own run of chance (xorshift), from 0 up to but not including 1.</summary>
    /// <returns>The number.</returns>
    private float NextFraction()
    {
        _random ^= _random << 13;
        _random ^= _random >> 17;
        _random ^= _random << 5;
        return (_random >> 8) * (1f / (1 << 24));
    }
}
