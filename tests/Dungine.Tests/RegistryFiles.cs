// 261210_code
// 261210_documentation

using Dungine.Rules;

namespace Dungine.Tests;

/// <summary>Gives a test's temporary AppData folder the floor registry, which every floor file needs to be read.</summary>
internal static class RegistryFiles
{
    /// <summary>Copies the shipped registry files into <c>DungeonCrawler/Registry</c> of a folder.</summary>
    /// <param name="root">The temporary AppData folder.</param>
    /// <returns>The same folder, for chaining.</returns>
    public static string Into(string root)
    {
        string target = Path.Combine(root, FloorRegistry.Folder);
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "AppData", FloorRegistry.Folder), "*.json"))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
        return root;
    }
}
