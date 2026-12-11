// 261211_code
// 261211_documentation

namespace Dungine.Rules;

/// <summary>
/// The undo and redo of one floor in the Dungeon Crawler Map Editor. It is shown the floor after each update; changes that
/// come one after another (a drag, a word being typed) are one step. It needs nothing but the floor, so it is tested without
/// a screen.
/// </summary>
internal sealed class FloorHistory
{
    private readonly Stack<FloorDocument> _undo = new();
    private readonly Stack<FloorDocument> _redo = new();
    private FloorDocument _checkpoint;
    private string _checkpointJson;
    private bool _open;

    /// <summary>Starts a history at a floor as it is.</summary>
    /// <param name="floor">The floor.</param>
    public FloorHistory(FloorDocument floor)
    {
        _checkpoint = floor;
        _checkpointJson = floor.ToJson();
    }

    /// <summary>Says whether there is a step to undo.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Says whether there is a step to redo.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Says whether a change is in hand, begun and not yet finished.</summary>
    public bool IsOpen => _open;

    /// <summary>Takes note of the floor as it is now.</summary>
    /// <param name="editor">The floor being edited.</param>
    /// <param name="idle">Whether the change in hand is finished: the button is up and nothing is being typed.</param>
    public void Observe(FloorEditor editor, bool idle)
    {
        FloorDocument now = editor.ToFile();
        string json = now.ToJson();
        if (json != _checkpointJson && !_open)
        {
            _undo.Push(_checkpoint);
            _redo.Clear();
            _open = true;
        }

        if (!idle || !_open)
            return;

        _open = false;
        if (json == _checkpointJson)
        {
            // The change was put back before it ended: it is no step.
            _undo.Pop();
            return;
        }

        _checkpoint = now;
        _checkpointJson = json;
    }

    /// <summary>Goes back a step.</summary>
    /// <param name="current">The floor as it is.</param>
    /// <returns>The floor as it was, or <see langword="null"/> if there is nothing to undo.</returns>
    public FloorDocument? Undo(FloorDocument current)
    {
        if (_undo.Count == 0)
            return null;

        _redo.Push(current);
        return _undo.Pop();
    }

    /// <summary>Goes forward a step that was undone.</summary>
    /// <param name="current">The floor as it is.</param>
    /// <returns>The floor as it was before the undo, or <see langword="null"/> if there is nothing to redo.</returns>
    public FloorDocument? Redo(FloorDocument current)
    {
        if (_redo.Count == 0)
            return null;

        _undo.Push(current);
        return _redo.Pop();
    }

    /// <summary>Takes the floor as it is as the point changes are measured from, without making a step of the difference.</summary>
    /// <param name="editor">The floor, after an undo, a redo or a save.</param>
    public void Resync(FloorEditor editor)
    {
        _checkpoint = editor.ToFile();
        _checkpointJson = _checkpoint.ToJson();
        _open = false;
    }
}
