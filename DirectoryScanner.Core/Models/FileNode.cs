namespace DirectoryScanner.Core.Models;

public sealed class FileNode : ScanNodeBase
{
    public FileNode(string name, string fullPath, long sizeBytes, bool isSymbolicLink = false)
        : base(name, fullPath, sizeBytes, isSymbolicLink)
    {
    }

    public override bool IsDirectory => false;
}
