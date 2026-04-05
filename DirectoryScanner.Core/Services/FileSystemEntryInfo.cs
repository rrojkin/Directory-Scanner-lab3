namespace DirectoryScanner.Core.Services;

public sealed class FileSystemEntryInfo
{
    public FileSystemEntryInfo(string name, string fullPath, bool isSymbolicLink)
    {
        Name = name;
        FullPath = fullPath;
        IsSymbolicLink = isSymbolicLink;
    }

    public string Name { get; }

    public string FullPath { get; }

    public bool IsSymbolicLink { get; }
}
