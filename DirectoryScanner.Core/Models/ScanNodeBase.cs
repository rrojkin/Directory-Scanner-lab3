namespace DirectoryScanner.Core.Models;

public abstract class ScanNodeBase
{
    protected ScanNodeBase(string name, string fullPath, long sizeBytes, bool isSymbolicLink)
    {
        Name = name;
        FullPath = fullPath;
        SizeBytes = sizeBytes;
        IsSymbolicLink = isSymbolicLink;
    }

    public string Name { get; }

    public string FullPath { get; }

    public long SizeBytes { get; internal set; }

    public double PercentOfParent { get; internal set; }

    public bool IsSymbolicLink { get; }

    public abstract bool IsDirectory { get; }
}
