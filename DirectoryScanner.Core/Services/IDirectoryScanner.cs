using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Core.Services;

public interface IDirectoryScanner
{
    Task<ScanSnapshot> ScanAsync(
        string rootPath,
        ScanOptions options,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken);
}
