using DirectoryScanner.Core.Services;

namespace DirectoryScanner.Tests.Helpers;

internal sealed class FakeFileSystemAbstraction : IFileSystemAbstraction
{
    private readonly Dictionary<string, FakeDirectory> _directories = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FakeFile> _files = new(StringComparer.OrdinalIgnoreCase);

    public void AddDirectory(
        string path,
        bool isSymbolicLink = false,
        Exception? enumerateFilesException = null,
        Exception? enumerateDirectoriesException = null)
    {
        var normalizedPath = NormalizePath(path);
        if (_directories.ContainsKey(normalizedPath))
        {
            throw new InvalidOperationException($"Directory '{normalizedPath}' already exists.");
        }

        var name = GetName(normalizedPath);
        var directory = new FakeDirectory(name, normalizedPath, isSymbolicLink, enumerateFilesException, enumerateDirectoriesException);
        _directories.Add(normalizedPath, directory);

        var parentPath = GetParentPath(normalizedPath);
        if (parentPath is not null && _directories.TryGetValue(parentPath, out var parent))
        {
            parent.ChildDirectories.Add(normalizedPath);
        }
    }

    public void AddFile(
        string path,
        long sizeBytes,
        bool isSymbolicLink = false,
        Exception? getSizeException = null)
    {
        var normalizedPath = NormalizePath(path);
        if (_files.ContainsKey(normalizedPath))
        {
            throw new InvalidOperationException($"File '{normalizedPath}' already exists.");
        }

        var parentPath = GetParentPath(normalizedPath)
            ?? throw new InvalidOperationException($"File '{normalizedPath}' must have a parent directory.");

        if (!_directories.TryGetValue(parentPath, out var parent))
        {
            throw new InvalidOperationException($"Parent directory '{parentPath}' does not exist.");
        }

        var file = new FakeFile(GetName(normalizedPath), normalizedPath, sizeBytes, isSymbolicLink, getSizeException);
        _files.Add(normalizedPath, file);
        parent.ChildFiles.Add(normalizedPath);
    }

    public bool DirectoryExists(string path)
    {
        return _directories.ContainsKey(NormalizePath(path));
    }

    public IEnumerable<FileSystemEntryInfo> EnumerateFiles(string directoryPath)
    {
        var directory = GetDirectory(directoryPath);
        if (directory.EnumerateFilesException is not null)
        {
            throw directory.EnumerateFilesException;
        }

        return directory.ChildFiles.Select(path =>
        {
            var file = _files[path];
            return new FileSystemEntryInfo(file.Name, file.FullPath, file.IsSymbolicLink);
        });
    }

    public IEnumerable<FileSystemEntryInfo> EnumerateDirectories(string directoryPath)
    {
        var directory = GetDirectory(directoryPath);
        if (directory.EnumerateDirectoriesException is not null)
        {
            throw directory.EnumerateDirectoriesException;
        }

        return directory.ChildDirectories.Select(path =>
        {
            var childDirectory = _directories[path];
            return new FileSystemEntryInfo(childDirectory.Name, childDirectory.FullPath, childDirectory.IsSymbolicLink);
        });
    }

    public long GetFileSize(string filePath)
    {
        var normalizedPath = NormalizePath(filePath);
        if (!_files.TryGetValue(normalizedPath, out var file))
        {
            throw new FileNotFoundException("The fake file was not found.", normalizedPath);
        }

        if (file.GetSizeException is not null)
        {
            throw file.GetSizeException;
        }

        return file.SizeBytes;
    }

    private FakeDirectory GetDirectory(string path)
    {
        var normalizedPath = NormalizePath(path);
        if (!_directories.TryGetValue(normalizedPath, out var directory))
        {
            throw new DirectoryNotFoundException($"The fake directory '{normalizedPath}' was not found.");
        }

        return directory;
    }

    private static string NormalizePath(string path)
    {
        var normalized = path.Replace('/', '\\').TrimEnd('\\');
        return normalized.Length == 2 && normalized[1] == ':' ? normalized + '\\' : normalized;
    }

    private static string GetName(string path)
    {
        var trimmed = path.TrimEnd('\\');
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrWhiteSpace(name) ? trimmed : name;
    }

    private static string? GetParentPath(string path)
    {
        if (path.EndsWith('\\'))
        {
            return null;
        }

        return Path.GetDirectoryName(path);
    }

    private sealed class FakeDirectory
    {
        public FakeDirectory(
            string name,
            string fullPath,
            bool isSymbolicLink,
            Exception? enumerateFilesException,
            Exception? enumerateDirectoriesException)
        {
            Name = name;
            FullPath = fullPath;
            IsSymbolicLink = isSymbolicLink;
            EnumerateFilesException = enumerateFilesException;
            EnumerateDirectoriesException = enumerateDirectoriesException;
        }

        public string Name { get; }

        public string FullPath { get; }

        public bool IsSymbolicLink { get; }

        public Exception? EnumerateFilesException { get; }

        public Exception? EnumerateDirectoriesException { get; }

        public List<string> ChildFiles { get; } = new();

        public List<string> ChildDirectories { get; } = new();
    }

    private sealed class FakeFile
    {
        public FakeFile(string name, string fullPath, long sizeBytes, bool isSymbolicLink, Exception? getSizeException)
        {
            Name = name;
            FullPath = fullPath;
            SizeBytes = sizeBytes;
            IsSymbolicLink = isSymbolicLink;
            GetSizeException = getSizeException;
        }

        public string Name { get; }

        public string FullPath { get; }

        public long SizeBytes { get; }

        public bool IsSymbolicLink { get; }

        public Exception? GetSizeException { get; }
    }
}
