// 261212_code
// 261212_documentation

using Dungine.Data;
using Dungine.Particles;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the particle emitter and the shipped torch particles.</summary>
public class ParticleEmitterTests
{
    private static readonly string[] TorchParticleFiles =
    [
        "Genre/DungeonCrawler/Effects/TorchFlameTips/TorchFlameTips.json",
        "Genre/DungeonCrawler/Effects/TorchCinders/TorchCinders.json",
    ];

    /// <summary>A small rising effect with a steady rate, used where the shipped one's numbers do not matter.</summary>
    private static ParticleEffect Rising(int maxParticles = 50, float perSecond = 20) => new(
        maxParticles, perSecond, 0.5f, 0.5f, 0.01f, 0.01f, 1, 2, -0.1f, 0.1f, -0.5f, -0.3f, 0, -0.1f, 0.2f, 0.5f, 2,
        0.03f, 0.01f, [Color.White, Color.Orange, Color.Red], 0.1f, 0.3f, 0.5f, 2, 4, 1.5f);

    /// <summary>The same seed gives the same particles, and another seed other ones.</summary>
    [Fact]
    public void TheSameSeedGivesTheSameParticles()
    {
        var first = new ParticleEmitter(Rising(), 7);
        var second = new ParticleEmitter(Rising(), 7);
        var other = new ParticleEmitter(Rising(), 8);
        first.Advance(1.5);
        second.Advance(1.5);
        other.Advance(1.5);

        Assert.Equal(first.Particles.ToArray(), second.Particles.ToArray());
        Assert.NotEqual(first.Particles.ToArray(), other.Particles.ToArray());
    }

    /// <summary>One long step and many short ones end the same, so every graphics style sees the same particles.</summary>
    [Fact]
    public void ALongStepMatchesManyShortOnes()
    {
        var once = new ParticleEmitter(Rising(), 3);
        var often = new ParticleEmitter(Rising(), 3);
        once.Advance(1.0);
        for (int frame = 0; frame < 12; frame++)
            often.Advance(1.0 / 12);

        Assert.Equal(once.Particles.ToArray(), often.Particles.ToArray());
    }

    /// <summary>The emitter never keeps more particles than the effect allows, and they rise, as cinders do.</summary>
    [Fact]
    public void ParticlesStayWithinTheLimitAndRise()
    {
        var emitter = new ParticleEmitter(Rising(maxParticles: 5, perSecond: 100), 1);
        emitter.Advance(0.5);

        Assert.Equal(5, emitter.Particles.Length);
        foreach (Particle particle in emitter.Particles)
            Assert.True(particle.Position.Y < 0, $"A particle at {particle.Position} has not risen.");
    }

    /// <summary>Every particle dies when its time is up: with none made, the emitter empties.</summary>
    [Fact]
    public void ParticlesDieWhenTheirTimeIsUp()
    {
        var emitter = new ParticleEmitter(Rising(), 2);
        emitter.Advance(1);
        Assert.False(emitter.Particles.IsEmpty);

        var quiet = new ParticleEmitter(Rising(perSecond: 0) with { BurstsPerSecond = 0 }, 2);
        quiet.Advance(3);
        Assert.True(quiet.Particles.IsEmpty);

        emitter.Clear();
        Assert.True(emitter.Particles.IsEmpty);
    }

    /// <summary>A particle fades in, passes through the colours in order, fades out and shrinks.</summary>
    [Fact]
    public void ColourAndSizeFollowTheParticlesLife()
    {
        var emitter = new ParticleEmitter(Rising(), 1);
        var born = new Particle(Vector2.Zero, Vector2.Zero, 0, 1, 0);
        var middle = born with { AgeSeconds = 0.5f };
        var dying = born with { AgeSeconds = 0.999f };

        Assert.Equal(0, emitter.ColorOf(born).A);
        Assert.Equal(255, emitter.ColorOf(middle).A);
        Assert.Equal(Color.Orange.R, emitter.ColorOf(middle).R);
        Assert.True(emitter.ColorOf(dying).A < 5);
        Assert.Equal(0.03f, emitter.SizeOf(born), 4);
        Assert.Equal(0.01f, emitter.SizeOf(born with { AgeSeconds = 1 }), 4);
    }

    /// <summary>Running a warm emitter makes no garbage, so particles cost the game no collections.</summary>
    [Fact]
    public void RunningMakesNoGarbage()
    {
        var emitter = new ParticleEmitter(Rising(), 4);
        emitter.Prewarm();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int frame = 0; frame < 600; frame++)
        {
            emitter.Advance(1.0 / 60);
            foreach (ref readonly Particle particle in emitter.Particles)
                _ = emitter.ColorOf(particle);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    /// <summary>A value out of range is an error that names the file and the setting.</summary>
    [Fact]
    public void BadValuesNameTheFileAndSetting()
    {
        var error = Assert.Throws<InvalidDataException>(() => (Rising() with { MaxLifeSeconds = 0.5f }).Validate("Cinders.json"));
        Assert.Contains("Cinders.json", error.Message);
        Assert.Contains("maxLifeSeconds", error.Message);
        Assert.Throws<InvalidDataException>(() => (Rising() with { Colors = [] }).Validate("Cinders.json"));
        Assert.Throws<InvalidDataException>(() => (Rising() with { FadeInFraction = 0.8f }).Validate("Cinders.json"));
        Assert.Throws<InvalidDataException>(() => (Rising() with { MaxParticles = 0 }).Validate("Cinders.json"));
    }

    /// <summary>The shipped torch effects (flame tips, then cinders) are named by the crawler's view, load, are valid, and rise.</summary>
    [Fact]
    public void ShippedTorchParticlesLoadAndRise()
    {
        var data = new GameData(TestAppData.Root);
        DungeonSettings settings = data.Load<DungeonSettings>("Genre/DungeonCrawler/UI/DungeonCrawlerUI.json");
        Assert.Equal(TorchParticleFiles, settings.View.TorchParticles);

        foreach (string file in TorchParticleFiles)
        {
            ParticleEffect effect = data.Load<ParticleEffect>(file).Validate(file);
            var emitter = new ParticleEmitter(effect, 11);
            emitter.Advance(5);
            Assert.False(emitter.Particles.IsEmpty, file);
            Assert.True(emitter.Particles.ToArray().Average(particle => particle.Position.Y) < 0, file);
        }
    }
}
