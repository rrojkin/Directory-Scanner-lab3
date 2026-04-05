namespace DirectoryScanner.Core.Models;

public sealed class DirectoryNode : ScanNodeBase
{
    private readonly List<ScanNodeBase> _children;

    public DirectoryNode(string name, string fullPath, long directFilesSizeBytes, IEnumerable<ScanNodeBase>? children = null)
        : base(name, fullPath, 0L, false)
    {
        DirectFilesSizeBytes = directFilesSizeBytes;
        _children = children?.ToList() ?? new List<ScanNodeBase>();
    }

    public long DirectFilesSizeBytes { get; internal set; }

    public IReadOnlyList<ScanNodeBase> Children => _children;

    public override bool IsDirectory => true;

    internal void AddChild(ScanNodeBase child)
    {
        _children.Add(child);
    }
}
