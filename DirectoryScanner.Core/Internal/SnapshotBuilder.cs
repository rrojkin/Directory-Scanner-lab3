using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Core.Internal;

internal sealed class SnapshotBuilder
{
    public ScanSnapshot Build(
        DirectoryScanState rootState,
        bool wasCanceled,
        DateTime startedAt,
        DateTime finishedAt,
        int processedDirectoriesCount,
        int processedFilesCount,
        IReadOnlyList<string> warnings)
    {
        var rootNode = BuildDirectoryNode(rootState);
        CalculateDirectorySizes(rootNode);
        ApplyPercentages(rootNode, 100d);

        return new ScanSnapshot(
            rootNode,
            wasCanceled,
            startedAt,
            finishedAt,
            processedDirectoriesCount,
            processedFilesCount,
            warnings);
    }

    private DirectoryNode BuildDirectoryNode(DirectoryScanState sourceState)
    {
        var stateSnapshot = sourceState.Capture();
        var directoryNode = NodeFactory.CreateDirectoryNode(sourceState.Name, sourceState.FullPath, stateSnapshot.DirectFilesSizeBytes);

        foreach (var childDirectory in stateSnapshot.ChildDirectories.OrderBy(static item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            directoryNode.AddChild(BuildDirectoryNode(childDirectory));
        }

        foreach (var childFile in stateSnapshot.ChildFiles.OrderBy(static item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            directoryNode.AddChild(NodeFactory.CloneFileNode(childFile));
        }

        return directoryNode;
    }

    private static long CalculateDirectorySizes(DirectoryNode directoryNode)
    {
        long totalSize = 0;

        foreach (var child in directoryNode.Children)
        {
            totalSize += child is DirectoryNode childDirectory
                ? CalculateDirectorySizes(childDirectory)
                : child.SizeBytes;
        }

        directoryNode.SizeBytes = totalSize;
        return totalSize;
    }

    private static void ApplyPercentages(DirectoryNode directoryNode, double percentOfParent)
    {
        directoryNode.PercentOfParent = percentOfParent;

        foreach (var child in directoryNode.Children)
        {
            child.PercentOfParent = PercentageCalculator.Calculate(child.SizeBytes, directoryNode.SizeBytes);

            if (child is DirectoryNode childDirectory)
            {
                ApplyPercentages(childDirectory, child.PercentOfParent);
            }
        }
    }
}
