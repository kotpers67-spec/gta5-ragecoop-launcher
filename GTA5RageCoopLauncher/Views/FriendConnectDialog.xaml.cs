using System;
using System.IO;
using GTA5RageCoopLauncher.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class FriendConnectDialog : ContentDialog
{
    private readonly DeepLinkInfo _info;
    private readonly IGameService _gameService;
    private readonly IModService _modService;
    private readonly ILoggerService _logger;

    public FriendConnectDialog(DeepLinkInfo info, IGameService gameService, IModService modService, ILoggerService logger)
    {
        _info = info;
        _gameService = gameService;
        _modService = modService;
        _logger = logger;

        InitializeComponent();

        ServerNameText.Text = _info.ServerName;
        VpnNameText.Text = _info.VpnName;
        AddressText.Text = _info.FullAddress;

        var detected = _gameService.DetectGamePath();
        GamePathBox.Text = detected ?? "";
        ValidateFolder();
    }

    private void ValidateFolder()
    {
        var path = GamePathBox.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(path))
        {
            FolderValidationText.Text = "Папка GTA V не указана.";
            return;
        }

        if (_gameService.IsValidGamePath(path))
        {
            FolderValidationText.Text = "Папка GTA V подтверждена (GTA5.exe найден).";
            StatusInfoBar.IsOpen = false;
        }
        else
        {
            FolderValidationText.Text = "В папке не найден GTA5.exe или PlayGTAV.exe.";
        }
    }

    private void GamePathBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ValidateFolder();
    }

    private async void BrowseGameFolder_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        picker.SuggestedStartLocation = PickerLocationId.ComputerFolder;
        picker.FileTypeFilter.Add("*");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var folder = await picker.PickSingleFolderAsync();
        if (folder != null)
        {
            GamePathBox.Text = folder.Path;
            ValidateFolder();
        }
    }

    private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        var gamePath = GamePathBox.Text?.Trim() ?? "";
        if (!_gameService.IsValidGamePath(gamePath))
        {
            args.Cancel = true;
            StatusInfoBar.Severity = InfoBarSeverity.Error;
            StatusInfoBar.Message = "Укажите корректную папку GTA V перед запуском.";
            StatusInfoBar.IsOpen = true;
            return;
        }

        try
        {
            var appRoot = AppDomain.CurrentDomain.BaseDirectory;

            // 1. Install missing mods / loaders
            if (!_modService.AreModLoadersInstalled(gamePath, out _))
            {
                _modService.InstallAllEmbeddedMods(gamePath);
            }
            if (!_modService.IsRageCoopClientInstalled(gamePath))
            {
                _modService.InstallRageCoopFromAdjacentZips(gamePath, appRoot, appRoot);
            }

            // 2. Write client settings
            _modService.UpdateClientSettings(gamePath, _info.FullAddress);
            _logger.Log($"Друг подключается: адрес {_info.FullAddress} записан в RageCoop.Client.Settings.xml.");

            // 3. Launch game
            if (!_gameService.LaunchGame(gamePath, out var launchErr))
            {
                args.Cancel = true;
                StatusInfoBar.Severity = InfoBarSeverity.Error;
                StatusInfoBar.Message = $"Ошибка запуска игры: {launchErr}";
                StatusInfoBar.IsOpen = true;
                return;
            }

            _logger.Log($"GTA V успешно запущена для подключения к {_info.FullAddress}.");
        }
        catch (Exception ex)
        {
            args.Cancel = true;
            StatusInfoBar.Severity = InfoBarSeverity.Error;
            StatusInfoBar.Message = $"Исключение: {ex.Message}";
            StatusInfoBar.IsOpen = true;
        }
    }
}
