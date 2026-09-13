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
    private readonly IModService _modService;
    public LauncherConfig Config { get; }

    [ObservableProperty]
    private int _defaultPort;

    [ObservableProperty]
    private int _navigationStyleIndex; // 0 = Sidebar, 1 = Tabs, 2 = Dashboard

    [ObservableProperty]
    private int _themeIndex; // 0 = System Mica, 1 = Dark, 2 = Light

    [ObservableProperty]
    private int _backgroundEffectIndex; // 0 = MicaAlt, 1 = Mica, 2 = LosSantosCinematic, 3 = LosSantosSunset, 4 = NeonNight, 5 = VinewoodSkyline, 6 = DelPerroTwilight, 7 = CyberPulse, 8 = Minimal

    [ObservableProperty]
    private double _backgroundDimming = 60;

    [ObservableProperty]
    private bool _isWallpaperSelected;

    [ObservableProperty]
    private string _tunnelBackend = "vpn_lan";

    [ObservableProperty]
    private int _menuKeyIndex; // 0 = F9, 1 = F11, 2 = F12

    [ObservableProperty]
    private bool _flipMenu; // false = Left, true = Right (anti-radar overlap)

    [ObservableProperty]
    private int _themePresetIndex; // 0 = Default, 1 = NeonPulse, 2 = LosSantosNight, 3 = ViceCity, 4 = Cyberpunk, 5 = StealthDark

    [ObservableProperty]
    private string _statusMessage = "";

    public event Action<NavigationStyle>? NavigationStyleChanged;

    public SettingsViewModel(LauncherConfig config, ILoggerService logger, IModService? modService = null)
    {
        Config = config;
        _logger = logger;
        _modService = modService ?? new ModService();

        DefaultPort = config.DefaultPort;
        NavigationStyleIndex = (int)config.NavigationStyle;
        ThemeIndex = config.Theme == "Light" ? 2 : config.Theme == "System" ? 0 : 1;
        TunnelBackend = config.TunnelBackend;

        // Initialize Background Visual Effect
        BackgroundEffectIndex = (int)config.BackgroundEffect;
        BackgroundDimming = config.BackgroundDimming > 0 ? config.BackgroundDimming * 100 : 60;
        IsWallpaperSelected = BackgroundEffectIndex >= 2 && BackgroundEffectIndex <= 7;

        // Initialize In-Game Menu Settings
        MenuKeyIndex = config.InGameMenuKey switch
        {
            "F11" => 1,
            "F12" => 2,
            _ => 0
        };

        FlipMenu = config.InGameFlipMenu;

        ThemePresetIndex = config.InGameThemePreset switch
        {
            "NeonPulse" => 1,
            "LosSantosNight" => 2,
            "ViceCity" => 3,
            "Cyberpunk" => 4,
            "StealthDark" => 5,
            _ => 0
        };
    }

    partial void OnBackgroundEffectIndexChanged(int value)
    {
        Config.BackgroundEffect = (BackgroundEffectType)value;
        IsWallpaperSelected = value >= 2 && value <= 7;

        try
        {
            if (App.MainWindowInstance != null)
            {
                App.MainWindowInstance.ApplyBackgroundEffect((BackgroundEffectType)value, BackgroundDimming / 100.0);
            }
        }
        catch
        {
            // Ignore UI thread / test environment exceptions
        }

        SaveConfigToFile();
        _logger.Log($"Фоновый визуальный эффект переключен на: {(BackgroundEffectType)value}");
    }

    partial void OnBackgroundDimmingChanged(double value)
    {
        Config.BackgroundDimming = Math.Clamp(value / 100.0, 0.10, 0.95);

        try
        {
            if (App.MainWindowInstance != null)
            {
                App.MainWindowInstance.ApplyBackgroundEffect((BackgroundEffectType)BackgroundEffectIndex, Config.BackgroundDimming);
            }
        }
        catch
        {
            // Ignore UI thread / test environment exceptions
        }

        SaveConfigToFile();
    }

    private void SaveConfigToFile()
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json");
        Config.Save(path);
    }

    [RelayCommand]
    private void SaveSettings()
    {
        Config.DefaultPort = DefaultPort;
        Config.NavigationStyle = (NavigationStyle)NavigationStyleIndex;
        Config.Theme = ThemeIndex == 2 ? "Light" : ThemeIndex == 0 ? "System" : "Dark";
        Config.TunnelBackend = TunnelBackend;
        Config.BackgroundEffect = (BackgroundEffectType)BackgroundEffectIndex;

        // Map In-Game Menu properties
        Config.InGameMenuKey = MenuKeyIndex switch
        {
            1 => "F11",
            2 => "F12",
            _ => "F9"
        };

        Config.InGameFlipMenu = FlipMenu;

        Config.InGameThemePreset = ThemePresetIndex switch
        {
            1 => "NeonPulse",
            2 => "LosSantosNight",
            3 => "ViceCity",
            4 => "Cyberpunk",
            5 => "StealthDark",
            _ => "Default"
        };

        // Map theme preset defaults into config
        switch (Config.InGameThemePreset)
        {
            case "NeonPulse":
                Config.InGameAccentColor = "#FF007F";
                Config.InGameBackgroundOpacity = 0.88;
                break;
            case "LosSantosNight":
                Config.InGameAccentColor = "#00E5FF";
                Config.InGameBackgroundOpacity = 0.90;
                break;
            case "ViceCity":
                Config.InGameAccentColor = "#FF00FF";
                Config.InGameBackgroundOpacity = 0.85;
                break;
            case "Cyberpunk":
                Config.InGameAccentColor = "#FFE600";
                Config.InGameBackgroundOpacity = 0.92;
                break;
            case "StealthDark":
                Config.InGameAccentColor = "#708090";
                Config.InGameBackgroundOpacity = 0.95;
                break;
            case "Default":
            default:
                Config.InGameAccentColor = "#00FFCC";
                Config.InGameBackgroundOpacity = 0.85;
                break;
        }

        SaveConfigToFile();

        // Update In-Game Menu XML if SelectedGamePath is valid
        if (!string.IsNullOrWhiteSpace(Config.SelectedGamePath))
        {
            try
            {
                var menuSettings = new InGameMenuSettings
                {
                    MenuKey = Config.InGameMenuKey,
                    FlipMenu = Config.InGameFlipMenu,
                    ThemePreset = Config.InGameThemePreset,
                    AccentColor = Config.InGameAccentColor,
                    BackgroundOpacity = Config.InGameBackgroundOpacity,
                    FontSize = Config.InGameFontSize
                };

                var backup = _modService.UpdateInGameMenuSettings(Config.SelectedGamePath, menuSettings);
                if (backup != null)
                {
                    _logger.Log($"Внутриигровые настройки RageCoop сохранены (бэкап: {Path.GetFileName(backup)}).");
                }
                else
                {
                    _logger.Log("Внутриигровые настройки RageCoop применены.");
                }
            }
            catch (Exception ex)
            {
                _logger.Log($"Предупреждение при обновлении XML внутриигрового меню: {ex.Message}", "WARN");
            }
        }

        NavigationStyleChanged?.Invoke(Config.NavigationStyle);
        StatusMessage = "Настройки успешно сохранены!";
        _logger.Log("Настройки лаунчера сохранены.");
    }
}
