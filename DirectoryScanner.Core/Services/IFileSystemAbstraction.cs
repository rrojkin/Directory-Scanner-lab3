namespace DirectoryScanner.Core.Services;

public interface IFileSystemAbstraction
{
    bool DirectoryExists(string path);

    IEnumerable<FileSystemEntryInfo> EnumerateFiles(string directoryPath);

    IEnumerable<FileSystemEntryInfo> EnumerateDirectories(string directoryPath);

    long GetFileSize(string filePath);
}
