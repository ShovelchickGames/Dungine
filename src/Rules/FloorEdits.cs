// 261211_code
// 261211_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>
/// The floors opened in the Dungeon Crawler Map Editor, by file. A floor keeps its changes while another is shown, until
/// they are saved or discarded. It needs nothing but the data, so it is tested without a screen.
/// </summary>
internal sealed class FloorEdits
{
    private readonly Dictionary<string, (FloorEditor Editor, string SavedJson)> _floors = [];

    /// <summary>Opens a floor: as it was left if it has unsaved changes, otherwise as its file is now.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The floor's path inside AppData.</param>
    /// <param name="limits">The most cells across or down and the highest floor number.</param>
    /// <returns>The floor's editor.</returns>
    /// <exception cref="InvalidDataException">The file is not a valid floor.</exception>
    public FloorEditor Open(GameData data, string file, DungeonLimits limits)
    {
        if (IsChanged(file))
            return _floors[file].Editor;

        _floors.Remove(file);
        FloorDocument floor = data.LoadFloor(file);
        floor.Validate(file, limits, data.FloorRegistry);
        var editor = FloorEditor.From(floor, data.FloorRegistry);
        _floors[file] = (editor, editor.ToFile().ToJson());
        return editor;
    }

    /// <summary>Says whether a floor differs from what was last loaded or saved.</summary>
    /// <param name="file">The floor's path inside AppData.</param>
    /// <returns><see langword="true"/> if the floor is open and has unsaved changes.</returns>
    public bool IsChanged(string file) =>
        _floors.TryGetValue(file, out (FloorEditor Editor, string SavedJson) floor) && floor.Editor.ToFile().ToJson() != floor.SavedJson;

    /// <summary>The files of the floors with unsaved changes, from the lowest floor number up.</summary>
    /// <returns>The files; none if everything is saved.</returns>
    public List<string> Changed() =>
        [.. _floors.Where(floor => IsChanged(floor.Key)).OrderBy(floor => floor.Value.Editor.Number).Select(floor => floor.Key)];

    /// <summary>The floor number of an open floor.</summary>
    /// <param name="file">The floor's path inside AppData.</param>
    /// <returns>The number.</returns>
    public int NumberOf(string file) => _floors[file].Editor.Number;

    /// <summary>Checks an open floor and writes it to its file, replacing what is there.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The floor's path inside AppData.</param>
    /// <exception cref="InvalidDataException">The edited floor is not valid.</exception>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public void Save(GameData data, string file)
    {
        FloorEditor editor = _floors[file].Editor;
        FloorDocument floor = editor.ToFile().WithWallStyles(data.FloorRegistry);
        floor.Validate(file, null, data.FloorRegistry);
        string json = floor.ToJson();
        data.WriteText(file, json);
        editor.AcceptSavedMap(floor);
        _floors[file] = (editor, json);
    }

    /// <summary>Puts another editor in place of an open floor's, as when an edit is undone; what was last saved is kept.</summary>
    /// <param name="file">The floor's path inside AppData.</param>
    /// <param name="editor">The editor to use from now on.</param>
    public void Replace(string file, FloorEditor editor) => _floors[file] = (editor, _floors[file].SavedJson);

    /// <summary>Forgets every open floor, and with them any unsaved changes.</summary>
    public void Clear() => _floors.Clear();
}
