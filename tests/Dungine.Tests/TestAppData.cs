// 261211_code
// 261211_documentation

namespace Dungine.Tests;

/// <summary>Where the tests find the shipped AppData: the copy the build puts beside the test assembly.</summary>
internal static class TestAppData
{
    /// <summary>The AppData folder beside the test assembly.</summary>
    public static readonly string Root = Path.Combine(AppContext.BaseDirectory, "AppData");
}
