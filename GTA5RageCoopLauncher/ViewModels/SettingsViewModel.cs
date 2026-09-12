using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ILoggerService _logger;
    public LauncherConfig Config { get; }

    [ObservableProperty]
    private int _defaultPort;

    [ObservableProperty]
    private int _navigationStyleIndex; // 0 = Sidebar, 1 = Tabs, 2 = Dashboard

    [ObservableProperty]
    private int _themeIndex; // 0 = System Mica, 1 = Dark, 2 = Light

    [ObservableProperty]
    private string _tunnelBackend = "vpn_lan";

    [ObservableProperty]
    private string _statusMessage = "";

    public event Action<NavigationStyle>? NavigationStyleChanged;

    public SettingsViewModel(LauncherConfig config, ILoggerService logger)
    {
        Config = config;
        _logger = logger;

        DefaultPort = config.DefaultPort;
        NavigationStyleIndex = (int)config.NavigationStyle;
        ThemeIndex = config.Theme == "Light" ? 2 : config.Theme == "System" ? 0 : 1;
        TunnelBackend = config.TunnelBackend;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        Config.DefaultPort = DefaultPort;
        Config.NavigationStyle = (NavigationStyle)NavigationStyleIndex;
        Config.Theme = ThemeIndex == 2 ? "Light" : ThemeIndex == 0 ? "System" : "Dark";
        Config.TunnelBackend = TunnelBackend;

        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json");
        Config.Save(path);

        NavigationStyleChanged?.Invoke(Config.NavigationStyle);
        StatusMessage = "Настройки успешно сохранены!";
        _logger.Log("Настройки лаунчера сохранены.");
    }
}
