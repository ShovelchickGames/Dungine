// 261212_code
// 261212_documentation

using Dungine.Particles;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the picture particles are drawn with.</summary>
public class ParticleArtTests
{
    /// <summary>The dot is white and solid at its heart, and clear at its corners so it blends into what is behind it.</summary>
    [Fact]
    public void TheDotIsSolidInTheMiddleAndClearAtTheCorners()
    {
        const int size = 32;
        var pixels = ParticleArt.PaintDot(size);

        Assert.Equal(size * size, pixels.Length);
        Assert.Equal(255, pixels[size / 2 * size + size / 2].A);
        Assert.Equal(0, pixels[0].A);
        Assert.Equal(0, pixels[size * size - 1].A);
        Assert.All(pixels, pixel => Assert.True(pixel.R == 255 && pixel.G == 255 && pixel.B == 255));
    }
}
