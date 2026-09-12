using System;
using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GTA5RageCoopLauncher.Services;
using Windows.ApplicationModel.DataTransfer;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class LogsViewModel : ObservableObject
{
    private readonly ILoggerService _logger;

    public ObservableCollection<string> Logs => _logger.Logs;

    [ObservableProperty]
    private string _statusMessage = "";

    public LogsViewModel(ILoggerService logger)
    {
        _logger = logger;
    }

    [RelayCommand]
    private void ClearLogs()
    {
        _logger.Clear();
        StatusMessage = "Журнал очищен.";
    }

    [RelayCommand]
    private void CopyAllLogs()
    {
        var text = string.Join(Environment.NewLine, _logger.Logs);
        var pkg = new DataPackage();
        pkg.SetText(text);
        Clipboard.SetContent(pkg);
        StatusMessage = "Логи скопированы в буфер обмена!";
    }

    [RelayCommand]
    private void ExportLogs()
    {
        try
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            var file = Path.Combine(folder, $"GTA5RageCoop_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            _logger.SaveToFile(file);
            StatusMessage = $"Лог сохранён на Рабочий стол: {Path.GetFileName(file)}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка экспорта: {ex.Message}";
        }
    }
}
