using System.IO;
using Forms = System.Windows.Forms;

namespace DirectoryScanner.Wpf.Services;

public sealed class FolderBrowserService : IFolderBrowserService
{
    public string? BrowseForFolder(string? initialPath)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            ShowNewFolderButton = false,
            SelectedPath = Directory.Exists(initialPath) ? initialPath : string.Empty
        };

        return dialog.ShowDialog() == Forms.DialogResult.OK
            ? dialog.SelectedPath
            : null;
    }
}
