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
}
