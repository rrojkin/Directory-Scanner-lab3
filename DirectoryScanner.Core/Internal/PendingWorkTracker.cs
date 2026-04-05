namespace DirectoryScanner.Core.Internal;

internal sealed class PendingWorkTracker
{
    private int _pendingCount;

    public PendingWorkTracker(int initialCount)
    {
        if (initialCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCount));
        }

        _pendingCount = initialCount;
    }

    public int PendingCount => Volatile.Read(ref _pendingCount);

    public bool IsCompleted => PendingCount == 0;

    public void Increment()
    {
        Interlocked.Increment(ref _pendingCount);
    }

    public int Decrement()
    {
        return Interlocked.Decrement(ref _pendingCount);
    }
}
