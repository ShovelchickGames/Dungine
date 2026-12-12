// 261212_code
// 261212_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>
/// How a stream of particles looks and moves, such as the cinders rising from a torch
/// (<c>AppData/Genre/DungeonCrawler/Effects/TorchCinders/TorchCinders.json</c>). Places and speeds are in the space of the thing the
/// particles come from: across is in parts of its width and down is in parts of its height, so a value of 1 is the whole
/// width or height. Down is positive, so a rising particle has a negative <paramref name="MinVelocityY"/>. Sizes are parts
/// of its height.
/// </summary>
/// <param name="MaxParticles">The most particles alive at once, from 1 to 4096; a particle that would be one more is not made.</param>
/// <param name="ParticlesPerSecond">How many particles are made each second, steadily.</param>
/// <param name="OriginX">Where across the thing they start, from 0 (its left edge) to 1 (its right edge).</param>
/// <param name="OriginY">Where down the thing they start, from 0 (its top) to 1 (its bottom).</param>
/// <param name="SpreadX">How far either side of the origin across a particle can start.</param>
/// <param name="SpreadY">How far above or below the origin a particle can start.</param>
/// <param name="MinLifeSeconds">The shortest a particle lives, above 0.</param>
/// <param name="MaxLifeSeconds">The longest a particle lives, no shorter than <paramref name="MinLifeSeconds"/>.</param>
/// <param name="MinVelocityX">The slowest a particle starts moving across, per second.</param>
/// <param name="MaxVelocityX">The fastest a particle starts moving across, per second.</param>
/// <param name="MinVelocityY">The slowest a particle starts moving down, per second (negative is up).</param>
/// <param name="MaxVelocityY">The fastest a particle starts moving down, per second (negative is up).</param>
/// <param name="AccelerationX">How much faster across a particle moves each second.</param>
/// <param name="AccelerationY">How much faster down a particle moves each second: negative lifts it, as hot air does.</param>
/// <param name="Drag">The part of its speed a particle loses each second, from 0 (none) to 1 (all of it).</param>
/// <param name="WobbleAcceleration">How hard a particle is pushed from side to side as it goes, per second.</param>
/// <param name="WobbleHertz">How many times a second it is pushed one way and back.</param>
/// <param name="StartSize">A particle's width and height as it is made.</param>
/// <param name="EndSize">A particle's width and height as it dies.</param>
/// <param name="Colors">The colours a particle passes through as it lives, evenly spaced from birth to death; at least one.</param>
/// <param name="FadeInFraction">The part of its life over which a particle fades in, from 0 to 1.</param>
/// <param name="FadeOutFraction">The part of its life at the end over which it fades out, from 0 to 1; with the fade-in, at most 1.</param>
/// <param name="BurstsPerSecond">How often, on average, a pop throws out a handful of extra particles at once; 0 for none.</param>
/// <param name="MinBurstCount">The fewest particles a pop throws out.</param>
/// <param name="MaxBurstCount">The most particles a pop throws out.</param>
/// <param name="BurstSpeedScale">How much faster a popped particle starts than a steady one.</param>
/// <param name="Stretch">How many times taller than wide a particle is drawn: 1 is round, more makes an upright tongue, as of flame.</param>
internal sealed record ParticleEffect(
    int MaxParticles, float ParticlesPerSecond, float OriginX, float OriginY, float SpreadX, float SpreadY,
    float MinLifeSeconds, float MaxLifeSeconds, float MinVelocityX, float MaxVelocityX, float MinVelocityY, float MaxVelocityY,
    float AccelerationX, float AccelerationY, float Drag, float WobbleAcceleration, float WobbleHertz,
    float StartSize, float EndSize, Color[] Colors, float FadeInFraction, float FadeOutFraction,
    float BurstsPerSecond = 0, int MinBurstCount = 0, int MaxBurstCount = 0, float BurstSpeedScale = 1, float Stretch = 1)
{
    /// <summary>The most particles one effect may keep.</summary>
    public const int ParticleLimit = 4096;

    /// <summary>Checks the values the effect could not run with.</summary>
    /// <param name="file">The effect's path, named in the error.</param>
    /// <returns>This effect.</returns>
    /// <exception cref="InvalidDataException">A value is out of its range; the message names the file and the setting.</exception>
    public ParticleEffect Validate(string file)
    {
        string? problem =
            MaxParticles is < 1 or > ParticleLimit ? $"\"maxParticles\" must be from 1 to {ParticleLimit}."
            : ParticlesPerSecond < 0 ? "\"particlesPerSecond\" must be 0 or more."
            : MinLifeSeconds <= 0 || MaxLifeSeconds < MinLifeSeconds ? "\"minLifeSeconds\" must be above 0 and \"maxLifeSeconds\" no smaller than it."
            : MaxVelocityX < MinVelocityX || MaxVelocityY < MinVelocityY ? "each \"maxVelocity\" must be no smaller than its \"minVelocity\"."
            : SpreadX < 0 || SpreadY < 0 ? "\"spreadX\" and \"spreadY\" must be 0 or more."
            : Drag is < 0 or > 1 ? "\"drag\" must be from 0 to 1."
            : WobbleHertz < 0 ? "\"wobbleHertz\" must be 0 or more."
            : StartSize < 0 || EndSize < 0 ? "\"startSize\" and \"endSize\" must be 0 or more."
            : Colors.Length == 0 ? "\"colors\" needs at least one colour."
            : FadeInFraction < 0 || FadeOutFraction < 0 || FadeInFraction + FadeOutFraction > 1
                ? "\"fadeInFraction\" and \"fadeOutFraction\" must be 0 or more and add up to at most 1."
            : BurstsPerSecond < 0 || MinBurstCount < 0 || MaxBurstCount < MinBurstCount || BurstSpeedScale < 0
                ? "\"burstsPerSecond\", \"minBurstCount\" and \"burstSpeedScale\" must be 0 or more, and \"maxBurstCount\" no smaller than \"minBurstCount\"."
            : Stretch <= 0 ? "\"stretch\" must be above 0."
            : null;
        return problem is null ? this : throw new InvalidDataException($"{file}: {problem}");
    }
}
