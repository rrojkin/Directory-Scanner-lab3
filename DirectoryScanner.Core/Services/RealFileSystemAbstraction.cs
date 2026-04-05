namespace DirectoryScanner.Core.Services;

public sealed class RealFileSystemAbstraction : IFileSystemAbstraction
{
    public bool DirectoryExists(string path)
    {
        return Directory.Exists(path);
    }

    public IEnumerable<FileSystemEntryInfo> EnumerateFiles(string directoryPath)
    {
        var directoryInfo = new DirectoryInfo(directoryPath);

        foreach (var fileInfo in directoryInfo.EnumerateFiles())
        {
            yield return new FileSystemEntryInfo(fileInfo.Name, fileInfo.FullName, fileInfo.LinkTarget is not null);
        }
    }

    public IEnumerable<FileSystemEntryInfo> EnumerateDirectories(string directoryPath)
    {
        var directoryInfo = new DirectoryInfo(directoryPath);

        foreach (var childDirectory in directoryInfo.EnumerateDirectories())
        {
            yield return new FileSystemEntryInfo(childDirectory.Name, childDirectory.FullName, childDirectory.LinkTarget is not null);
        }
    }

    public long GetFileSize(string filePath)
    {
        return new FileInfo(filePath).Length;
    }
}
