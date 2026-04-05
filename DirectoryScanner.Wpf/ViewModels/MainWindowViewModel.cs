using System.Collections.ObjectModel;
using DirectoryScanner.Core.Models;
using DirectoryScanner.Core.Services;
using DirectoryScanner.Wpf.Commands;
using DirectoryScanner.Wpf.Services;

namespace DirectoryScanner.Wpf.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IDirectoryScanner _directoryScanner;
    private readonly IFolderBrowserService _folderBrowserService;

    private string _selectedPath = string.Empty;
    private int _maxWorkers = Math.Max(1, Environment.ProcessorCount);
    private bool _isScanning;
    private string _statusText = "Выберите папку и запустите сканирование.";
    private CancellationTokenSource? _scanCancellationTokenSource;

    public MainWindowViewModel(IDirectoryScanner directoryScanner, IFolderBrowserService folderBrowserService)
    {
        _directoryScanner = directoryScanner ?? throw new ArgumentNullException(nameof(directoryScanner));
        _folderBrowserService = folderBrowserService ?? throw new ArgumentNullException(nameof(folderBrowserService));

        RootNodes = new ObservableCollection<ScanNodeViewModel>();
        BrowseCommand = new RelayCommand(BrowseForFolder, () => !IsScanning);
        StartScanCommand = new AsyncRelayCommand(StartScanAsync, CanStartScan);
        CancelCommand = new RelayCommand(CancelScan, () => IsScanning);
    }

    public string SelectedPath
    {
        get => _selectedPath;
        set
        {
            if (SetProperty(ref _selectedPath, value))
            {
                RaiseCommandStateChanged();
            }
        }
    }

    public int MaxWorkers
    {
        get => _maxWorkers;
        set
        {
            var sanitizedValue = value < 1 ? 1 : value;
            if (SetProperty(ref _maxWorkers, sanitizedValue))
            {
                RaiseCommandStateChanged();
            }
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                RaiseCommandStateChanged();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public ObservableCollection<ScanNodeViewModel> RootNodes { get; }

    public RelayCommand BrowseCommand { get; }

    public AsyncRelayCommand StartScanCommand { get; }

    public RelayCommand CancelCommand { get; }

    private bool CanStartScan()
    {
        return !IsScanning && !string.IsNullOrWhiteSpace(SelectedPath);
    }

    private void BrowseForFolder()
    {
        var selectedFolder = _folderBrowserService.BrowseForFolder(SelectedPath);
        if (!string.IsNullOrWhiteSpace(selectedFolder))
        {
            SelectedPath = selectedFolder;
        }
    }

    private async Task StartScanAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedPath))
        {
            StatusText = "Сначала выберите папку.";
            return;
        }

        IsScanning = true;
        StatusText = "Сканирование запущено...";
        RootNodes.Clear();

        _scanCancellationTokenSource?.Dispose();
        _scanCancellationTokenSource = new CancellationTokenSource();

        var progress = new Progress<ScanProgress>(ApplyProgress);

        try
        {
            var snapshot = await _directoryScanner.ScanAsync(
                SelectedPath,
                new ScanOptions(MaxWorkers),
                progress,
                _scanCancellationTokenSource.Token);

            ApplySnapshot(snapshot);
            StatusText = BuildCompletedStatus(snapshot);
        }
        catch (Exception exception)
        {
            StatusText = $"Ошибка: {exception.Message}";
        }
        finally
        {
            _scanCancellationTokenSource?.Dispose();
            _scanCancellationTokenSource = null;
            IsScanning = false;
        }
    }

    private void CancelScan()
    {
        _scanCancellationTokenSource?.Cancel();
        StatusText = "Отмена запрошена. Ожидается завершение активных worker-ов...";
    }

    private void ApplyProgress(ScanProgress progress)
    {
        ApplySnapshot(progress.Snapshot);

        if (progress.Snapshot.WasCanceled)
        {
            StatusText = BuildCompletedStatus(progress.Snapshot);
            return;
        }

        StatusText =
            $"Сканирование выполняется. Директорий: {progress.Snapshot.ProcessedDirectoriesCount}, файлов: {progress.Snapshot.ProcessedFilesCount}, в очереди: {progress.PendingDirectoriesCount}.";
    }

    private void ApplySnapshot(ScanSnapshot snapshot)
    {
        RootNodes.Clear();

        if (snapshot.Root is not null)
        {
            RootNodes.Add(new ScanNodeViewModel(snapshot.Root));
        }
    }

    private string BuildCompletedStatus(ScanSnapshot snapshot)
    {
        var stateText = snapshot.WasCanceled ? "Сканирование отменено" : "Сканирование завершено";
        return $"{stateText}. Директорий: {snapshot.ProcessedDirectoriesCount}, файлов: {snapshot.ProcessedFilesCount}, предупреждений: {snapshot.Warnings.Count}.";
    }

    private void RaiseCommandStateChanged()
    {
        BrowseCommand.RaiseCanExecuteChanged();
        StartScanCommand.RaiseCanExecuteChanged();
        CancelCommand.RaiseCanExecuteChanged();
    }
}
