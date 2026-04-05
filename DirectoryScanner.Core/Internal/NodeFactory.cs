using DirectoryScanner.Core.Models;
using DirectoryScanner.Core.Services;

namespace DirectoryScanner.Core.Internal;

internal static class NodeFactory
{
    public static DirectoryScanState CreateRootState(string rootPath)
    {
        var fullPath = Path.GetFullPath(rootPath);
        return new DirectoryScanState(GetDisplayName(fullPath), fullPath);
    }

    public static DirectoryScanState CreateDirectoryState(FileSystemEntryInfo entryInfo)
    {
        return new DirectoryScanState(entryInfo.Name, entryInfo.FullPath);
    }

    public static DirectoryNode CreateDirectoryNode(string name, string fullPath, long directFilesSizeBytes)
    {
        return new DirectoryNode(name, fullPath, directFilesSizeBytes);
    }

    public static FileNode CreateFileNode(FileSystemEntryInfo entryInfo, long sizeBytes)
    {
        return new FileNode(entryInfo.Name, entryInfo.FullPath, sizeBytes, entryInfo.IsSymbolicLink);
    }

    public static FileNode CloneFileNode(FileNode source)
    {
        return new FileNode(source.Name, source.FullPath, source.SizeBytes, source.IsSymbolicLink);
    }

    private static string GetDisplayName(string fullPath)
    {
        var trimmedPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var name = Path.GetFileName(trimmedPath);

        return string.IsNullOrWhiteSpace(name) ? trimmedPath : name;
    }
}
