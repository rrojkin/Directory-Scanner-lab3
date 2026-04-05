using System.Collections.ObjectModel;
using System.Globalization;
using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Wpf.ViewModels;

public sealed class ScanNodeViewModel : ViewModelBase
{
    public ScanNodeViewModel(ScanNodeBase sourceNode)
    {
        Name = sourceNode.Name;
        FullPath = sourceNode.FullPath;
        SizeBytes = sourceNode.SizeBytes;
        PercentOfParent = sourceNode.PercentOfParent;
        IsDirectory = sourceNode.IsDirectory;
        Icon = IsDirectory ? "📁" : "📄";
        DisplayText = BuildDisplayText(sourceNode);

        if (sourceNode is DirectoryNode directoryNode)
        {
            Children = new ObservableCollection<ScanNodeViewModel>(
                directoryNode.Children.Select(static child => new ScanNodeViewModel(child)));
        }
        else
        {
            Children = new ObservableCollection<ScanNodeViewModel>();
        }
    }

    public string Name { get; }

    public string FullPath { get; }

    public long SizeBytes { get; }

    public double PercentOfParent { get; }

    public bool IsDirectory { get; }

    public string Icon { get; }

    public string DisplayText { get; }

    public ObservableCollection<ScanNodeViewModel> Children { get; }

    private static string BuildDisplayText(ScanNodeBase sourceNode)
    {
        return string.Format(
            CultureInfo.CurrentCulture,
            "{0} ({1} bytes, {2:F1}%)",
            sourceNode.Name,
            sourceNode.SizeBytes,
            sourceNode.PercentOfParent);
    }
}
