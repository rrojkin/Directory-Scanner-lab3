namespace DirectoryScanner.Core.Internal;

internal static class PercentageCalculator
{
    public static double Calculate(long childSizeBytes, long parentSizeBytes)
    {
        if (parentSizeBytes <= 0)
        {
            return 0d;
        }

        return childSizeBytes * 100d / parentSizeBytes;
    }
}
