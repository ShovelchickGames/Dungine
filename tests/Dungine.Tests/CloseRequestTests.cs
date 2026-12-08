// 261208_code
// 261208_documentation

using Xunit;

namespace Dungine.Tests;

/// <summary>Tests for which requests to close the game are held for a question.</summary>
public class CloseRequestTests
{
    /// <summary>Only a quit with no window close before it, on macOS, ends the game at once.</summary>
    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(false, true, true, true)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, false, true)]
    public void MacQuitCommandIsNotHeld(bool isClose, bool afterClose, bool isMac, bool held) =>
        Assert.Equal(held, WindowLimits.HoldsRequest(isClose, afterClose, isMac));

    /// <summary>Only the left button going down is remembered as a press.</summary>
    [Fact]
    public void OnlyALeftButtonDownIsAPress()
    {
        Assert.True(WindowLimits.IsLeftPress(0x401, 1));
        Assert.False(WindowLimits.IsLeftPress(0x401, 3));
        Assert.False(WindowLimits.IsLeftPress(0x402, 1));
    }
}
