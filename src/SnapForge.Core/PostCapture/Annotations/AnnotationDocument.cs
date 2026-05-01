namespace SnapForge.Core.PostCapture.Annotations;

/// <summary>
/// Mutable list of annotations layered on top of a single capture, with
/// undo / redo support. The editor's ViewModel wraps this.
/// </summary>
public sealed class AnnotationDocument
{
    private readonly List<Annotation> _annotations = new();
    private readonly Stack<EditorOperation> _undo = new();
    private readonly Stack<EditorOperation> _redo = new();

    public IReadOnlyList<Annotation> Annotations => _annotations;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public void Add(Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        _annotations.Add(annotation);
        _undo.Push(new AddOperation(annotation));
        _redo.Clear();
    }

    public bool Remove(Annotation annotation)
    {
        int index = _annotations.IndexOf(annotation);
        if (index < 0)
        {
            return false;
        }

        _annotations.RemoveAt(index);
        _undo.Push(new RemoveOperation(annotation, index));
        _redo.Clear();
        return true;
    }

    public void Clear()
    {
        if (_annotations.Count == 0)
        {
            return;
        }

        var snapshot = _annotations.ToArray();
        _annotations.Clear();
        _undo.Push(new ClearOperation(snapshot));
        _redo.Clear();
    }

    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        var op = _undo.Pop();
        op.Undo(_annotations);
        _redo.Push(op);
    }

    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        var op = _redo.Pop();
        op.Redo(_annotations);
        _undo.Push(op);
    }

    private abstract record EditorOperation
    {
        public abstract void Undo(List<Annotation> list);

        public abstract void Redo(List<Annotation> list);
    }

    private sealed record AddOperation(Annotation Item) : EditorOperation
    {
        public override void Undo(List<Annotation> list) => list.Remove(Item);

        public override void Redo(List<Annotation> list) => list.Add(Item);
    }

    private sealed record RemoveOperation(Annotation Item, int Index) : EditorOperation
    {
        public override void Undo(List<Annotation> list) => list.Insert(Index, Item);

        public override void Redo(List<Annotation> list) => list.Remove(Item);
    }

    private sealed record ClearOperation(IReadOnlyList<Annotation> Snapshot) : EditorOperation
    {
        public override void Undo(List<Annotation> list) => list.AddRange(Snapshot);

        public override void Redo(List<Annotation> list) => list.Clear();
    }
}
