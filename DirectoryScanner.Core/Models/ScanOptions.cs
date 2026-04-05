namespace DirectoryScanner.Core.Models;

public sealed class ScanOptions
{
    public ScanOptions(int maxWorkers)
    {
        if (maxWorkers <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWorkers), "MaxWorkers must be greater than zero.");
        }

        MaxWorkers = maxWorkers;
    }

    public int MaxWorkers { get; }
}
