using System.Collections.Concurrent;
using DirectoryScanner.Core.Internal;
using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Core.Services;

public sealed class DirectoryScanner : IDirectoryScanner
{
    private const int ProgressIntervalMilliseconds = 200;

    private readonly IFileSystemAbstraction _fileSystem;
    private readonly SnapshotBuilder _snapshotBuilder = new();

    public DirectoryScanner(IFileSystemAbstraction fileSystem)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
    }

    public Task<ScanSnapshot> ScanAsync(
        string rootPath,
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        ArgumentNullException.ThrowIfNull(options);

        return Task.Run(
            () => ScanCore(rootPath, options, progress, cancellationToken),
            CancellationToken.None);
    }

    private ScanSnapshot ScanCore(
        string rootPath,
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var normalizedRootPath = Path.GetFullPath(rootPath);
        if (!_fileSystem.DirectoryExists(normalizedRootPath))
        {
            throw new DirectoryNotFoundException($"Directory '{normalizedRootPath}' was not found.");
        }

        var startedAt = DateTime.UtcNow;
        var rootState = NodeFactory.CreateRootState(normalizedRootPath);
        var queue = new ConcurrentQueue<DirectoryScanState>();
        var queueSignal = new SemaphoreSlim(0);
        var pendingWork = new PendingWorkTracker(1);
        var warnings = new ConcurrentQueue<string>();
        int processedDirectoriesCount = 0;
        int processedFilesCount = 0;
        long lastProgressTick = 0;

        queue.Enqueue(rootState);
        queueSignal.Release();

        using var cancellationRegistration = cancellationToken.Register(() => queueSignal.Release(options.MaxWorkers));

        var workerTasks = new Task[options.MaxWorkers];
        for (var workerIndex = 0; workerIndex < workerTasks.Length; workerIndex++)
        {
            workerTasks[workerIndex] = Task.Run(
                () => WorkerLoop(
                    rootState,
                    queue,
                    queueSignal,
                    pendingWork,
                    warnings,
                    progress,
                    startedAt,
                    options.MaxWorkers,
                    cancellationToken,
                    ref processedDirectoriesCount,
                    ref processedFilesCount,
                    ref lastProgressTick));
        }

        Task.WaitAll(workerTasks);

        var finishedAt = DateTime.UtcNow;
        var finalSnapshot = _snapshotBuilder.Build(
            rootState,
            cancellationToken.IsCancellationRequested,
            startedAt,
            finishedAt,
            Volatile.Read(ref processedDirectoriesCount),
            Volatile.Read(ref processedFilesCount),
            warnings.ToArray());

        progress?.Report(new ScanProgress(finalSnapshot, pendingWork.PendingCount));
        return finalSnapshot;
    }

    private void WorkerLoop(
        DirectoryScanState rootState,
        ConcurrentQueue<DirectoryScanState> queue,
        SemaphoreSlim queueSignal,
        PendingWorkTracker pendingWork,
        ConcurrentQueue<string> warnings,
        IProgress<ScanProgress>? progress,
        DateTime startedAt,
        int maxWorkers,
        CancellationToken cancellationToken,
        ref int processedDirectoriesCount,
        ref int processedFilesCount,
        ref long lastProgressTick)
    {
        while (true)
        {
            queueSignal.Wait();

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (!queue.TryDequeue(out var currentDirectory))
            {
                if (pendingWork.IsCompleted)
                {
                    break;
                }

                continue;
            }

            ProcessDirectory(
                currentDirectory,
                queue,
                queueSignal,
                pendingWork,
                warnings,
                cancellationToken,
                maxWorkers,
                ref processedDirectoriesCount,
                ref processedFilesCount);

            TryReportProgress(
                rootState,
                progress,
                pendingWork,
                warnings,
                startedAt,
                cancellationToken.IsCancellationRequested,
                processedDirectoriesCount,
                processedFilesCount,
                ref lastProgressTick,
                force: false);
        }
    }

    private void ProcessDirectory(
        DirectoryScanState currentDirectory,
        ConcurrentQueue<DirectoryScanState> queue,
        SemaphoreSlim queueSignal,
        PendingWorkTracker pendingWork,
        ConcurrentQueue<string> warnings,
        CancellationToken cancellationToken,
        int maxWorkers,
        ref int processedDirectoriesCount,
        ref int processedFilesCount)
    {
        try
        {
            foreach (var fileEntry in SafeEnumerate(
                         () => _fileSystem.EnumerateFiles(currentDirectory.FullPath),
                         currentDirectory.FullPath,
                         "enumerating files",
                         warnings))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                if (fileEntry.IsSymbolicLink)
                {
                    continue;
                }

                try
                {
                    var fileSize = _fileSystem.GetFileSize(fileEntry.FullPath);
                    currentDirectory.AddFile(NodeFactory.CreateFileNode(fileEntry, fileSize));
                    Interlocked.Increment(ref processedFilesCount);
                }
                catch (Exception exception) when (IsRecoverableFileSystemException(exception))
                {
                    warnings.Enqueue($"Skipped file '{fileEntry.FullPath}': {exception.Message}");
                }
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            foreach (var childDirectoryEntry in SafeEnumerate(
                         () => _fileSystem.EnumerateDirectories(currentDirectory.FullPath),
                         currentDirectory.FullPath,
                         "enumerating directories",
                         warnings))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                if (childDirectoryEntry.IsSymbolicLink)
                {
                    continue;
                }

                var childDirectoryState = NodeFactory.CreateDirectoryState(childDirectoryEntry);
                currentDirectory.AddChildDirectory(childDirectoryState);

                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                pendingWork.Increment();
                queue.Enqueue(childDirectoryState);
                queueSignal.Release();
            }
        }
        finally
        {
            Interlocked.Increment(ref processedDirectoriesCount);

            if (pendingWork.Decrement() == 0)
            {
                queueSignal.Release(maxWorkers);
            }
        }
    }

    private void TryReportProgress(
        DirectoryScanState rootState,
        IProgress<ScanProgress>? progress,
        PendingWorkTracker pendingWork,
        ConcurrentQueue<string> warnings,
        DateTime startedAt,
        bool wasCanceled,
        int processedDirectoriesCount,
        int processedFilesCount,
        ref long lastProgressTick,
        bool force)
    {
        if (progress is null)
        {
            return;
        }

        var currentTick = Environment.TickCount64;
        var previousTick = Volatile.Read(ref lastProgressTick);
        if (!force && currentTick - previousTick < ProgressIntervalMilliseconds)
        {
            return;
        }

        Interlocked.Exchange(ref lastProgressTick, currentTick);

        var snapshot = _snapshotBuilder.Build(
            rootState,
            wasCanceled,
            startedAt,
            DateTime.UtcNow,
            Volatile.Read(ref processedDirectoriesCount),
            Volatile.Read(ref processedFilesCount),
            warnings.ToArray());

        progress.Report(new ScanProgress(snapshot, pendingWork.PendingCount));
    }

    private static IReadOnlyList<FileSystemEntryInfo> SafeEnumerate(
        Func<IEnumerable<FileSystemEntryInfo>> enumerate,
        string path,
        string operation,
        ConcurrentQueue<string> warnings)
    {
        try
        {
            return enumerate().ToList();
        }
        catch (Exception exception) when (IsRecoverableFileSystemException(exception))
        {
            warnings.Enqueue($"Skipped directory '{path}' while {operation}: {exception.Message}");
            return Array.Empty<FileSystemEntryInfo>();
        }
    }

    private static bool IsRecoverableFileSystemException(Exception exception)
    {
        return exception is UnauthorizedAccessException
            or DirectoryNotFoundException
            or FileNotFoundException
            or PathTooLongException
            or IOException;
    }
}
