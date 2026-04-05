using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Core.Internal;

internal sealed class DirectoryScanState
{
    private readonly object _syncRoot = new();
    private readonly List<FileNode> _childFiles = new();
    private readonly List<DirectoryScanState> _childDirectories = new();
    private long _directFilesSizeBytes;

    public DirectoryScanState(string name, string fullPath)
    {
        Name = name;
        FullPath = fullPath;
    }

    public string Name { get; }

    public string FullPath { get; }

    public void AddFile(FileNode fileNode)
    {
        lock (_syncRoot)
        {
            _childFiles.Add(fileNode);
            _directFilesSizeBytes += fileNode.SizeBytes;
        }
    }

    public void AddChildDirectory(DirectoryScanState childDirectory)
    {
        lock (_syncRoot)
        {
            _childDirectories.Add(childDirectory);
        }
    }

    public DirectoryScanStateSnapshot Capture()
    {
        lock (_syncRoot)
        {
            return new DirectoryScanStateSnapshot(
                _directFilesSizeBytes,
                _childFiles.ToList(),
                _childDirectories.ToList());
        }
    }
}

internal sealed class DirectoryScanStateSnapshot
{
    public DirectoryScanStateSnapshot(
        long directFilesSizeBytes,
        IReadOnlyList<FileNode> childFiles,
        IReadOnlyList<DirectoryScanState> childDirectories)
    {
        DirectFilesSizeBytes = directFilesSizeBytes;
        ChildFiles = childFiles;
        ChildDirectories = childDirectories;
    }

    public long DirectFilesSizeBytes { get; }

    public IReadOnlyList<FileNode> ChildFiles { get; }

    public IReadOnlyList<DirectoryScanState> ChildDirectories { get; }
}
