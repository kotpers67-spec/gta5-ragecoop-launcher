using System;
using System.IO;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class PlayerViewModel : ObservableObject
{
    private readonly IGameService _gameService;
    private readonly IModService _modService;
    private readonly ILoggerService _logger;

    public LauncherConfig Config { get; }

    [ObservableProperty]
    private string _gamePath = "";

    [ObservableProperty]
    private bool _isGamePathValid;

    [ObservableProperty]
    private string _targetServerAddress = "";

    [ObservableProperty]
    private bool _areModsReady;

    [ObservableProperty]
    private string _modsStatusText = "Проверка компонентов...";

    [ObservableProperty]
    private string _gameEditionText = "";

    [ObservableProperty]
    private string _statusMessage = "";

    public PlayerViewModel(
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
        IsGamePathValid = _gameService.IsValidGamePath(GamePath);
        TargetServerAddress = config.DefaultPlayerAddress ?? "";

        CheckMods();
    }

    public void CheckMods()
    {
        if (!IsGamePathValid)
        {
            AreModsReady = false;
            ModsStatusText = "Папка GTA V не выбрана или не содержит GTA5.exe.";
            GameEditionText = "";
            return;
        }

        var isPirate = _gameService.IsPiratedCopy(GamePath);
        var version = _gameService.GetGameVersion(GamePath) ?? "не определена";
        var edition = isPirate ? "Пиратская копия (No-SocialClub / Goldberg / Repack)" : "Официальное издание (Steam / Epic / Rockstar)";
        GameEditionText = $"Издание: {edition} | Версия: {version}";

        var loadersOk = _modService.AreModLoadersInstalled(GamePath, out var missing);
        var clientOk = _modService.IsRageCoopClientInstalled(GamePath);

        if (loadersOk && clientOk)
        {
            AreModsReady = true;
            ModsStatusText = "Все моды установлены и готовы к игре (Script Hook V, SHVDN, RageCoop Client).";
        }
        else
        {
            AreModsReady = false;
            var missingList = missing.ToList();
            if (!clientOk) missingList.Add("RageCoop.Client.dll");
            ModsStatusText = $"Не хватает файлов мода: {string.Join(", ", missingList)}. Лаунчер попробует установить их автоматически при запуске.";
        }
    }

    [RelayCommand]
    private void ConnectAndLaunch()
    {
        if (!IsGamePathValid)
        {
            StatusMessage = "Укажите корректную папку GTA V с GTA5.exe или PlayGTAV.exe.";
            _logger.Log(StatusMessage, "WARN");
            return;
        }

        string normalized;
        try
        {
            normalized = _modService.NormalizeAddress(TargetServerAddress);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _logger.Log($"Ошибка валидации адреса: {ex.Message}", "ERROR");
            return;
        }

        var appRoot = AppDomain.CurrentDomain.BaseDirectory;

        // Auto install mod loaders from adjacent zips if missing
        if (!_modService.AreModLoadersInstalled(GamePath, out _))
        {
            _logger.Log("Попытка установки загрузчиков модов из zip архивов...");
            var messages = _modService.InstallModLoadersFromAdjacentZips(GamePath, appRoot);
            foreach (var msg in messages) _logger.Log(msg);
        }

        // Auto install RageCoop client from adjacent zips if missing
        if (!_modService.IsRageCoopClientInstalled(GamePath))
        {
            _logger.Log("Попытка установки RageCoop Client из zip архивов...");
            var messages = _modService.InstallRageCoopFromAdjacentZips(GamePath, appRoot, appRoot);
            foreach (var msg in messages) _logger.Log(msg);
        }

        // Final check
        if (!_modService.AreModLoadersInstalled(GamePath, out var stillMissing))
        {
            StatusMessage = $"В папке GTA V не хватает: {string.Join(", ", stillMissing)}. Положите ScriptHookV.zip рядом с лаунчером или установите вручную.";
            _logger.Log(StatusMessage, "ERROR");
            return;
        }

        // Update XML settings
        try
        {
            var backup = _modService.UpdateClientSettings(GamePath, normalized);
            if (backup != null)
            {
                _logger.Log($"Настройки RageCoop обновлены (бэкап: {Path.GetFileName(backup)}).");
            }
            else
            {
                _logger.Log("Настройки RageCoop успешно записаны.");
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Не удалось обновить RageCoop.Client.Settings.xml: {ex.Message}";
            _logger.Log(StatusMessage, "ERROR");
            return;
        }

        // Save last used address
        Config.DefaultPlayerAddress = normalized;
        Config.Save(Path.Combine(appRoot, "launcher_config.json"));

        // Launch GTA V
        _logger.Log("Запуск GTA V...");
        if (_gameService.LaunchGame(GamePath, out var launchError))
        {
            StatusMessage = $"Адрес {normalized} записан! Игра GTA V успешно запущена. В игре нажмите F9 (или F12) для подключения.";
            _logger.Log(StatusMessage);
        }
        else
        {
            StatusMessage = launchError;
            _logger.Log(launchError, "ERROR");
        }
    }

    public void SetGamePath(string path)
    {
        GamePath = path;
        IsGamePathValid = _gameService.IsValidGamePath(path);
        Config.SelectedGamePath = path;
        Config.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json"));
        CheckMods();
    }
}
