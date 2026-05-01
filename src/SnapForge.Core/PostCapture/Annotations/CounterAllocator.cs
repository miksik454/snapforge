namespace SnapForge.Core.PostCapture.Annotations;

/// <summary>
/// Hands out the next number for the "numbered marker" annotation tool.
/// Resets when the document is cleared so step screenshots restart from 1.
/// </summary>
public sealed class CounterAllocator
{
    private int _next = 1;

    public int Peek() => _next;

    public int Next() => _next++;

    public void Reset() => _next = 1;
}
