namespace DirectoryScanner.Wpf.Services;

public interface IFolderBrowserService
{
    string? BrowseForFolder(string? initialPath);
}
