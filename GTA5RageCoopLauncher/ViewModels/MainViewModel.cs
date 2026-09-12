using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public LauncherConfig Config { get; }
    public ILoggerService Logger { get; }
    public IGameService GameService { get; }
    public IModService ModService { get; }
    public INetworkService NetworkService { get; }
    public ITunnelService TunnelService { get; }
    public IServerService ServerService { get; }
    public IProtocolService ProtocolService { get; }

    public HostViewModel HostVm { get; }
    public PlayerViewModel PlayerVm { get; }
    public ModsViewModel ModsVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public LogsViewModel LogsVm { get; }
    public DashboardViewModel DashboardVm { get; }

    [ObservableProperty]
    private NavigationStyle _currentNavStyle;

    [ObservableProperty]
    private bool _isSidebarVisible;

    [ObservableProperty]
    private bool _isTabsVisible;

    [ObservableProperty]
    private bool _isDashboardVisible;

    public MainViewModel()
    {
        var appRoot = AppDomain.CurrentDomain.BaseDirectory;
        var configPath = Path.Combine(appRoot, "launcher_config.json");
        Config = LauncherConfig.Load(configPath);

        // Core Services
        Logger = new LoggerService();
        GameService = new GameService();
        ModService = new ModService();
        NetworkService = new NetworkService();
        TunnelService = new TunnelService();
        ServerService = new ServerService();
        ProtocolService = new ProtocolService();

        // ViewModels
        HostVm = new HostViewModel(Config, GameService, ModService, NetworkService, TunnelService, ServerService, Logger, ProtocolService);
        PlayerVm = new PlayerViewModel(Config, GameService, ModService, Logger);
        ModsVm = new ModsViewModel(Config, GameService, ModService, Logger);
        SettingsVm = new SettingsViewModel(Config, Logger);
        LogsVm = new LogsViewModel(Logger);
        DashboardVm = new DashboardViewModel(HostVm, PlayerVm);

        SettingsVm.NavigationStyleChanged += style =>
        {
            UpdateNavStyle(style);
        };

        UpdateNavStyle(Config.NavigationStyle);
        Logger.Log("GTA5 RAGECOOP Launcher (Windows 11 Native WinUI 3) инициализирован.");
    }

    public void UpdateNavStyle(NavigationStyle style)
    {
        CurrentNavStyle = style;
        IsSidebarVisible = style == NavigationStyle.Sidebar;
        IsTabsVisible = style == NavigationStyle.Tabs;
        IsDashboardVisible = style == NavigationStyle.Dashboard;
    }
}
