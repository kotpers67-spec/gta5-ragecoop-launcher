using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class ModsViewModel : ObservableObject
{
    private readonly IGameService _gameService;
    private readonly IModService _modService;
    private readonly ILoggerService _logger;

    public LauncherConfig Config { get; }

    [ObservableProperty]
    private string _gamePath = "";

    [ObservableProperty]
    private ObservableCollection<ModComponentInfo> _components = new();

    [ObservableProperty]
    private ObservableCollection<ModUpdateInfo> _updates = new();

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hasUpdatesAvailable;

    [ObservableProperty]
    private string _statusMessage = "";

    public ModsViewModel(
        LauncherConfig config,
        IGameService gameService,
        IModService modService,
        ILoggerService logger)
    {
        Config = config;
        _gameService = gameService;
        _modService = modService;
        _logger = logger;

        GamePath = !string.IsNullOrEmpty(config.SelectedGamePath)
            ? config.SelectedGamePath
            : _gameService.DetectGamePath() ?? "";

        RefreshComponents();
    }

    [RelayCommand]
    public void RefreshComponents()
    {
        Components.Clear();
        var items = _modService.CheckModComponents(GamePath);
        foreach (var item in items)
        {
            Components.Add(item);
        }
    }

    [RelayCommand]
    private void InstallEmbeddedMods()
    {
        if (!_gameService.IsValidGamePath(GamePath))
        {
            StatusMessage = "Сначала выберите корректную папку GTA V с GTA5.exe.";
            _logger.Log(StatusMessage, "WARN");
            return;
        }

        _logger.Log("Установка базовых встроенных модов (Script Hook V, SHVDN, RageCoop)...");
        var msgs = _modService.InstallAllEmbeddedMods(GamePath);
        foreach (var msg in msgs)
        {
            _logger.Log(msg);
        }

        RefreshComponents();
        StatusMessage = "Базовые встроенные моды успешно установлены в GTA V!";
    }

    [RelayCommand]
    private void UnloadAllMods()
    {
        if (!_gameService.IsValidGamePath(GamePath))
        {
            StatusMessage = "Сначала выберите корректную папку GTA V с GTA5.exe.";
            _logger.Log(StatusMessage, "WARN");
            return;
        }

        _logger.Log("Выгрузка и очистка всех модов, плагинов и скриптов из GTA V...");
        var msgs = _modService.UnloadAllModsFromGame(GamePath, createBackup: true);
        foreach (var msg in msgs)
        {
            _logger.Log(msg);
        }

        RefreshComponents();
        StatusMessage = "Все моды, плагины и скрипты успешно выгружены из GTA V. Игра возвращена в чистый исходный вид!";
    }

    [RelayCommand]
    private void ResetToFactoryDefaults()
    {
        if (!_gameService.IsValidGamePath(GamePath))
        {
            StatusMessage = "Сначала выберите корректную папку GTA V с GTA5.exe.";
            _logger.Log(StatusMessage, "WARN");
            return;
        }

        _logger.Log("Сброс модов к заводским настройкам...");
        var msgs = _modService.ResetToFactoryDefaults(GamePath);
        foreach (var msg in msgs)
        {
            _logger.Log(msg);
        }

        RefreshComponents();
        StatusMessage = "Моды и конфигурации успешно сброшены к чистым заводским настройкам!";
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task CheckOnlineUpdates()
    {
        IsBusy = true;
        StatusMessage = "Проверка обновлений модов на GitHub...";
        _logger.Log("Запрос свежих версий модов через GitHub API...");

        Updates.Clear();
        var list = await _modService.CheckOnlineUpdatesAsync();
        bool anyUpdate = false;
        foreach (var item in list)
        {
            Updates.Add(item);
            if (item.HasUpdate) anyUpdate = true;
            _logger.Log($"Мод: {item.ModName} | Текущая: {item.CurrentVersion} | Последняя: {item.LatestVersion}");
        }

        HasUpdatesAvailable = anyUpdate;
        StatusMessage = anyUpdate
            ? "Обнаружены новые версии модов на GitHub!"
            : "Все моды актуальны. Используются последние проверенные сборки.";
        IsBusy = false;
    }

    [RelayCommand]
    private void AutoInstallFromZips()
    {
        if (!_gameService.IsValidGamePath(GamePath))
        {
            StatusMessage = "Сначала выберите корректную папку GTA V.";
            _logger.Log(StatusMessage, "WARN");
            return;
        }

        var appRoot = AppDomain.CurrentDomain.BaseDirectory;
        _logger.Log("Поиск локальных ZIP-архивов модов...");

        var loaderMsgs = _modService.InstallModLoadersFromAdjacentZips(GamePath, appRoot);
        foreach (var msg in loaderMsgs) _logger.Log(msg);

        var coopMsgs = _modService.InstallRageCoopFromAdjacentZips(GamePath, appRoot, appRoot);
        foreach (var msg in coopMsgs) _logger.Log(msg);

        RefreshComponents();
        StatusMessage = "Установка из архивов завершена!";
    }

    [RelayCommand]
    private void OpenDownloadLink(string url)
    {
        if (!string.IsNullOrEmpty(url))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
                _logger.Log($"Открыта страница загрузки: {url}");
            }
            catch (Exception ex)
            {
                _logger.Log($"Ошибка открытия браузера: {ex.Message}", "ERROR");
            }
        }
    }

    public void HandleDroppedFile(string filePath)
    {
        if (!File.Exists(filePath) || !filePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return;

        var name = Path.GetFileName(filePath).ToLowerInvariant();
        var appRoot = AppDomain.CurrentDomain.BaseDirectory;

        try
        {
            if (name.Contains("scripthookvdotnet"))
            {
                _modService.ExtractZip(filePath, GamePath);
                _logger.Log($"Распакован {Path.GetFileName(filePath)} в корень GTA V.");
            }
            else if (name.Contains("scripthookv"))
            {
                _modService.ExtractZip(filePath, GamePath);
                _logger.Log($"Распакован {Path.GetFileName(filePath)} в корень GTA V.");
            }
            else if (name.Contains("server"))
            {
                _modService.ExtractZip(filePath, Path.Combine(appRoot, "server"));
                _logger.Log($"Распакован сервер из {Path.GetFileName(filePath)} в server/.");
            }
            else if (name.Contains("client") || name.Contains("ragecoop"))
            {
                _modService.ExtractZip(filePath, Path.Combine(GamePath, "scripts"));
                _logger.Log($"Распакован клиент из {Path.GetFileName(filePath)} в scripts/.");
            }

            RefreshComponents();
            StatusMessage = $"Архив {Path.GetFileName(filePath)} успешно установлен!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка распаковки: {ex.Message}";
            _logger.Log(StatusMessage, "ERROR");
        }
    }
}
