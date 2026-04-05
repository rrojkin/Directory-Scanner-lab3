using DirectoryScanner.Core.Services;
using DirectoryScanner.Wpf.Services;
using DirectoryScanner.Wpf.ViewModels;
using DirectoryScanner.Wpf.Views;

namespace DirectoryScanner.Wpf;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        var scanner = new DirectoryScanner.Core.Services.DirectoryScanner(new RealFileSystemAbstraction());
        var folderBrowserService = new FolderBrowserService();
        var viewModel = new MainWindowViewModel(scanner, folderBrowserService);

        var window = new MainWindow
        {
            DataContext = viewModel
        };

        MainWindow = window;
        window.Show();
    }
}
