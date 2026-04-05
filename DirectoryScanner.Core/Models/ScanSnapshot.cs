namespace DirectoryScanner.Core.Models;

public sealed class ScanSnapshot
{
    public ScanSnapshot(
        DirectoryNode? root,
        bool wasCanceled,
        DateTime startedAt,
        DateTime finishedAt,
        int processedDirectoriesCount,
        int processedFilesCount,
        IReadOnlyList<string> warnings)
    {
        Root = root;
        WasCanceled = wasCanceled;
        StartedAt = startedAt;
        FinishedAt = finishedAt;
        ProcessedDirectoriesCount = processedDirectoriesCount;
        ProcessedFilesCount = processedFilesCount;
        Warnings = warnings;
    }

    public DirectoryNode? Root { get; }

    public bool WasCanceled { get; }

    public DateTime StartedAt { get; }

    public DateTime FinishedAt { get; }

    public int ProcessedDirectoriesCount { get; }

    public int ProcessedFilesCount { get; }

    public IReadOnlyList<string> Warnings { get; }
}
