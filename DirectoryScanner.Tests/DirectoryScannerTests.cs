using DirectoryScanner.Core.Models;
using DirectoryScanner.Tests.Helpers;

namespace DirectoryScanner.Tests;

public sealed class DirectoryScannerTests
{
    private const string RootPath = @"C:\Root";

    [Fact]
    public async Task EmptyDirectory_ShouldProduceZeroSizedRoot()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);

        var snapshot = await ScanAsync(fileSystem, 4);

        Assert.NotNull(snapshot.Root);
        Assert.False(snapshot.WasCanceled);
        Assert.Equal(0L, snapshot.Root!.SizeBytes);
        Assert.Empty(snapshot.Root.Children);
        Assert.Equal(1, snapshot.ProcessedDirectoriesCount);
        Assert.Equal(0, snapshot.ProcessedFilesCount);
    }

    [Fact]
    public async Task DirectoryWithOnlyFiles_ShouldCalculateCorrectTotalSize()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);
        fileSystem.AddFile($@"{RootPath}\a.txt", 10);
        fileSystem.AddFile($@"{RootPath}\b.bin", 30);

        var snapshot = await ScanAsync(fileSystem, 4);

        Assert.NotNull(snapshot.Root);
        Assert.Equal(40L, snapshot.Root!.SizeBytes);
        Assert.Collection(
            snapshot.Root.Children,
            child =>
            {
                Assert.Equal("a.txt", child.Name);
                Assert.Equal(10L, child.SizeBytes);
                Assert.Equal(25d, child.PercentOfParent, 5);
            },
            child =>
            {
                Assert.Equal("b.bin", child.Name);
                Assert.Equal(30L, child.SizeBytes);
                Assert.Equal(75d, child.PercentOfParent, 5);
            });
    }

    [Fact]
    public async Task NestedDirectories_ShouldCalculateRecursiveSizesCorrectly()
    {
        var fileSystem = CreateComplexFileSystem();

        var snapshot = await ScanAsync(fileSystem, 4);

        Assert.NotNull(snapshot.Root);
        var root = snapshot.Root!;

        Assert.Equal(40L, root.SizeBytes);
        Assert.Equal(100d, root.PercentOfParent, 5);

        var docs = Assert.IsType<DirectoryNode>(root.Children[0]);
        var images = Assert.IsType<DirectoryNode>(root.Children[1]);
        var rootFile = Assert.IsType<FileNode>(root.Children[2]);

        Assert.Equal(15L, docs.SizeBytes);
        Assert.Equal(37.5d, docs.PercentOfParent, 5);
        Assert.Equal(20L, images.SizeBytes);
        Assert.Equal(50d, images.PercentOfParent, 5);
        Assert.Equal(5L, rootFile.SizeBytes);
        Assert.Equal(12.5d, rootFile.PercentOfParent, 5);
    }

    [Fact]
    public async Task WorkersCountOne_ShouldStillProcessCorrectly()
    {
        var snapshot = await ScanAsync(CreateComplexFileSystem(), 1);

        AssertSnapshotMatchesComplexTree(snapshot);
    }

    [Fact]
    public async Task WorkersCountTwoTimesProcessorCount_ShouldProcessCorrectly()
    {
        var workerCount = Math.Max(1, Environment.ProcessorCount * 2);
        var snapshot = await ScanAsync(CreateComplexFileSystem(), workerCount);

        AssertSnapshotMatchesComplexTree(snapshot);
    }

    [Fact]
    public async Task WorkersCountHundred_ShouldProcessCorrectly()
    {
        var snapshot = await ScanAsync(CreateComplexFileSystem(), 100);

        AssertSnapshotMatchesComplexTree(snapshot);
    }

    [Fact]
    public async Task SymbolicLinks_ShouldBeIgnored()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);
        fileSystem.AddDirectory($@"{RootPath}\real");
        fileSystem.AddDirectory($@"{RootPath}\link-dir", isSymbolicLink: true);
        fileSystem.AddFile($@"{RootPath}\real\real.txt", 25);
        fileSystem.AddFile($@"{RootPath}\linked.txt", 999, isSymbolicLink: true);

        var snapshot = await ScanAsync(fileSystem, 8);

        Assert.NotNull(snapshot.Root);
        var root = snapshot.Root!;
        Assert.Equal(25L, root.SizeBytes);
        Assert.DoesNotContain(root.Children, child => child.Name == "link-dir");
        Assert.DoesNotContain(root.Children, child => child.Name == "linked.txt");
    }

    [Fact]
    public async Task Cancellation_ShouldReturnPartialSnapshot()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);

        for (var directoryIndex = 0; directoryIndex < 20; directoryIndex++)
        {
            var childDirectoryPath = $@"{RootPath}\Dir{directoryIndex:D2}";
            fileSystem.AddDirectory(childDirectoryPath);

            for (var fileIndex = 0; fileIndex < 50; fileIndex++)
            {
                fileSystem.AddFile($@"{childDirectoryPath}\File{fileIndex:D2}.dat", 1);
            }
        }

        using var cancellationTokenSource = new CancellationTokenSource();
        var progress = new InlineProgress<ScanProgress>(progressValue =>
        {
            if (progressValue.Snapshot.ProcessedDirectoriesCount >= 1)
            {
                cancellationTokenSource.Cancel();
            }
        });

        var snapshot = await ScanAsync(fileSystem, 1, progress, cancellationTokenSource.Token);

        Assert.True(snapshot.WasCanceled);
        Assert.NotNull(snapshot.Root);
        Assert.NotEmpty(snapshot.Root!.Children);
        Assert.True(snapshot.ProcessedDirectoriesCount < 21);
    }

    [Fact]
    public async Task DeepHierarchy_ShouldNotDeadlock()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);

        var currentPath = RootPath;
        for (var depth = 0; depth < 250; depth++)
        {
            var nextPath = $@"{currentPath}\Level{depth:D3}";
            fileSystem.AddDirectory(nextPath);
            fileSystem.AddFile($@"{nextPath}\file{depth:D3}.txt", 1);
            currentPath = nextPath;
        }

        var snapshot = await ScanAsync(fileSystem, 1).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(snapshot.Root);
        Assert.Equal(250L, snapshot.Root!.SizeBytes);
        Assert.Equal(251, snapshot.ProcessedDirectoriesCount);
    }

    [Fact]
    public async Task UnauthorizedOrBrokenEntries_ShouldNotCrashWholeScan()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);
        fileSystem.AddDirectory($@"{RootPath}\good");
        fileSystem.AddDirectory(
            $@"{RootPath}\broken",
            enumerateDirectoriesException: new UnauthorizedAccessException("No access."));
        fileSystem.AddFile($@"{RootPath}\root.txt", 10);
        fileSystem.AddFile(
            $@"{RootPath}\broken-file.bin",
            999,
            getSizeException: new IOException("Broken file."));
        fileSystem.AddFile($@"{RootPath}\good\good.txt", 5);

        var snapshot = await ScanAsync(fileSystem, 4);

        Assert.NotNull(snapshot.Root);
        Assert.Equal(15L, snapshot.Root!.SizeBytes);
        Assert.True(snapshot.Warnings.Count >= 2);
    }

    private static FakeFileSystemAbstraction CreateComplexFileSystem()
    {
        var fileSystem = new FakeFileSystemAbstraction();
        fileSystem.AddDirectory(RootPath);
        fileSystem.AddDirectory($@"{RootPath}\docs");
        fileSystem.AddDirectory($@"{RootPath}\docs\letters");
        fileSystem.AddDirectory($@"{RootPath}\images");
        fileSystem.AddDirectory($@"{RootPath}\images\raw");
        fileSystem.AddFile($@"{RootPath}\root.bin", 5);
        fileSystem.AddFile($@"{RootPath}\docs\guide.pdf", 10);
        fileSystem.AddFile($@"{RootPath}\docs\letters\cover.txt", 5);
        fileSystem.AddFile($@"{RootPath}\images\photo.jpg", 12);
        fileSystem.AddFile($@"{RootPath}\images\raw\source.raw", 8);
        return fileSystem;
    }

    private static async Task<ScanSnapshot> ScanAsync(
        FakeFileSystemAbstraction fileSystem,
        int workers,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var scanner = new DirectoryScanner.Core.Services.DirectoryScanner(fileSystem);
        return await scanner.ScanAsync(RootPath, new ScanOptions(workers), progress, cancellationToken);
    }

    private static void AssertSnapshotMatchesComplexTree(ScanSnapshot snapshot)
    {
        Assert.NotNull(snapshot.Root);
        Assert.False(snapshot.WasCanceled);
        Assert.Equal(5, snapshot.ProcessedDirectoriesCount);
        Assert.Equal(5, snapshot.ProcessedFilesCount);
        Assert.Equal(40L, snapshot.Root!.SizeBytes);

        var expected = """
DIR|Root|40|100
  DIR|docs|15|37.5
    DIR|letters|5|33.3333
      FILE|cover.txt|5|100
    FILE|guide.pdf|10|66.6667
  DIR|images|20|50
    DIR|raw|8|40
      FILE|source.raw|8|100
    FILE|photo.jpg|12|60
  FILE|root.bin|5|12.5
""";

        Assert.Equal(
            expected.ReplaceLineEndings().TrimEnd(),
            TreeAssert.SerializeTree(snapshot.Root).ReplaceLineEndings().TrimEnd());
    }
}
