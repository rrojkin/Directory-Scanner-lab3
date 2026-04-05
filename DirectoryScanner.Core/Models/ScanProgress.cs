namespace DirectoryScanner.Core.Models;

public sealed class ScanProgress
{
    public ScanProgress(ScanSnapshot snapshot, int pendingDirectoriesCount)
    {
        Snapshot = snapshot;
        PendingDirectoriesCount = pendingDirectoriesCount;
    }

    public ScanSnapshot Snapshot { get; }

    public int PendingDirectoriesCount { get; }
}
