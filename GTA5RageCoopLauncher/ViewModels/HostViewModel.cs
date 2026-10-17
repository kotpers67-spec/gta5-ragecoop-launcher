using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Windows.ApplicationModel.DataTransfer;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class HostViewModel : ObservableObject
{
    private readonly IGameService _gameService;
    private readonly IModService _modService;
    private readonly INetworkService _networkService;
    private readonly ITunnelService _tunnelService;
    private readonly IServerService _serverService;
    private readonly IProtocolService _protocolService;
    private readonly ILoggerService _logger;

    public LauncherConfig Config { get; }

    [ObservableProperty]
    private string _gamePath = "";

    [ObservableProperty]
    private bool _isGamePathValid;

    [ObservableProperty]
    private bool _isServerRunning;

    [ObservableProperty]
    private string _serverStatusText = "Сервер остановлен";

    [ObservableProperty]
    private int _serverPort = 4499;

    [ObservableProperty]
    private string _serverName = "GTA 5 Coop Server";

    [ObservableProperty]
    private string _selectedBackend = "VPN / Локальная сеть";

    [ObservableProperty]
    private ObservableCollection<NetworkAdapterInfo> _adapters = new();

    [ObservableProperty]
    private NetworkAdapterInfo? _selectedAdapter;

    [ObservableProperty]
    private string _vpnAdapterName = "Не обнаружен";

    [ObservableProperty]
    private string _vpnIpAddress = "";

    [ObservableProperty]
    private ObservableCollection<VpnClientPackage> _vpns = new();

    [ObservableProperty]
    private VpnClientPackage? _selectedVpn;

    [ObservableProperty]
    private string _publicAddress = "";

    [ObservableProperty]
    private string _claimUrl = "";

    [ObservableProperty]
    private string _shareAddress = "";

    [ObservableProperty]
    private string _deepLinkUrl = "";

    [ObservableProperty]
    private bool _canCopyAddress;

    [ObservableProperty]
    private string _statusMessage = "";

    public HostViewModel(
        LauncherConfig config,
        IGameService gameService,
        IModService modService,
        INetworkService networkService,
        ITunnelService tunnelService,
        IServerService serverService,
        ILoggerService logger,
        IProtocolService? protocolService = null)
    {
        Config = config;
        _gameService = gameService;
        _modService = modService;
        _networkService = networkService;
        _tunnelService = tunnelService;
        _serverService = serverService;
        _logger = logger;
        _protocolService = protocolService ?? new ProtocolService();

        GamePath = !string.IsNullOrEmpty(config.SelectedGamePath)
            ? config.SelectedGamePath
            : _gameService.DetectGamePath() ?? "";
        IsGamePathValid = _gameService.IsValidGamePath(GamePath);
        ServerPort = config.DefaultPort;

        RefreshNetworkInfo();

        _serverService.ServerStateChanged += running =>
        {
            App.MainWindowInstance?.DispatcherQueue?.TryEnqueue(() =>
            {
                IsServerRunning = running;
                ServerStatusText = running ? "Сервер активен (работает)" : "Сервер остановлен";
                UpdateShareAddress();
            });
        };

        _serverService.ServerOutput += line =>
        {
            _logger.Log($"[Server] {line}");
        };

        _tunnelService.PublicAddressFound += addr =>
        {
            App.MainWindowInstance?.DispatcherQueue?.TryEnqueue(() =>
            {
                PublicAddress = addr;
                UpdateShareAddress();
                StatusMessage = $"Playit UDP туннель активен: {addr}";
                _logger.Log($"[Tunnel] Публичный адрес: {addr}");
            });
        };

        _tunnelService.ClaimUrlFound += url =>
        {
            App.MainWindowInstance?.DispatcherQueue?.TryEnqueue(() =>
            {
                ClaimUrl = url;
                StatusMessage = "Требуется разовая привязка агента Playit. Нажмите «Привязать Playit в браузере».";
                _logger.Log($"[Tunnel] Ссылка для привязки Playit: {url}");
            });
        };

        _tunnelService.TunnelOutput += line =>
        {
            _logger.Log($"[Tunnel] {line}");
        };
    }

    partial void OnSelectedAdapterChanged(NetworkAdapterInfo? value)
    {
        if (value != null)
        {
            VpnAdapterName = value.Name;
            VpnIpAddress = value.IpAddress;
        }
        UpdateShareAddress();
    }

    partial void OnServerPortChanged(int value)
    {
        UpdateShareAddress();
    }

    partial void OnServerNameChanged(string value)
    {
        UpdateShareAddress();
    }

    public void RefreshNetworkInfo()
    {
        Adapters.Clear();
        var all = _networkService.GetNetworkAdapters(Config.VpnAdapterKeywords);
        foreach (var a in all)
        {
            Adapters.Add(a);
        }

        var preferred = Adapters.FirstOrDefault(a => a.IsVpn) ?? Adapters.FirstOrDefault();
        SelectedAdapter = preferred;

        if (SelectedAdapter != null)
        {
            VpnAdapterName = SelectedAdapter.Name;
            VpnIpAddress = SelectedAdapter.IpAddress;
            _logger.Log($"Выбран активный адаптер: {SelectedAdapter.DisplayName}");
        }
        else
        {
            VpnAdapterName = "Сетевые адаптеры не найдены";
            VpnIpAddress = "";
        }

        Vpns.Clear();
        var appRoot = AppDomain.CurrentDomain.BaseDirectory;
        var vpnList = _networkService.GetSupportedVpns(appRoot);
        foreach (var v in vpnList)
        {
            Vpns.Add(v);
        }
        SelectedVpn = Vpns.FirstOrDefault(v => v.IsInstalled) ?? Vpns.FirstOrDefault();

        UpdateShareAddress();
    }

    private void UpdateShareAddress()
    {
        if (SelectedBackend.Contains("Playit"))
        {
            ShareAddress = !string.IsNullOrEmpty(PublicAddress) ? PublicAddress : "";
        }
        else
        {
            ShareAddress = !string.IsNullOrEmpty(VpnIpAddress) ? $"{VpnIpAddress}:{ServerPort}" : "";
        }
        CanCopyAddress = !string.IsNullOrEmpty(ShareAddress);

        var ip = !string.IsNullOrEmpty(VpnIpAddress) ? VpnIpAddress : "127.0.0.1";
        var port = ServerPort > 0 ? ServerPort : 4499;
        var sName = string.IsNullOrWhiteSpace(ServerName) ? "GTA 5 Coop Server" : ServerName.Trim();
        var vpnName = SelectedAdapter?.IsVpn == true ? SelectedAdapter.VpnType : (SelectedAdapter?.AdapterType ?? "VPN / LAN");

        DeepLinkUrl = _protocolService.CreateDeepLink(ip, port, sName, vpnName);
    }

    [RelayCommand]
    private void RefreshNetwork()
    {
        RefreshNetworkInfo();
        StatusMessage = "Сетевые адаптеры обновлены.";
    }

    [RelayCommand]
    private void ToggleServer()
    {
        if (IsServerRunning)
        {
            _serverService.StopServer();
            _tunnelService.StopTunnel();
            StatusMessage = "Сервер остановлен.";
            _logger.Log("Сервер остановлен пользователем.");
        }
        else
        {
            var appRoot = AppDomain.CurrentDomain.BaseDirectory;

            // Auto install server if missing
            if (!_modService.IsRageCoopServerInstalled(appRoot))
            {
                _modService.InstallRageCoopFromAdjacentZips(GamePath, appRoot, appRoot);
            }

            // If using Playit tunnel, start it first
            if (SelectedBackend.Contains("Playit"))
            {
                _logger.Log("Запуск Playit.gg UDP туннеля...");
                if (!_tunnelService.StartPlayit(appRoot, ServerPort, out var tunnelErr))
                {
                    StatusMessage = tunnelErr;
                    _logger.Log(tunnelErr, "ERROR");
                    return;
                }
            }

            _logger.Log($"Запуск сервера RageCoop на порту {ServerPort}...");
            if (_serverService.StartServer(appRoot, Config.ServerExe, out var error))
            {
                StatusMessage = "Сервер успешно запущен!";
                _logger.Log("Сервер запущен успешно.");
            }
            else
            {
                StatusMessage = error;
                _logger.Log(error, "ERROR");
            }
        }
    }

    [RelayCommand]
    private void OpenVpn()
    {
        if (SelectedVpn != null && SelectedVpn.IsInstalled)
        {
            if (_networkService.LaunchSpecificVpn(SelectedVpn, out var err))
            {
                StatusMessage = $"{SelectedVpn.Name} запущен.";
                _logger.Log($"{SelectedVpn.Name} запущен.");
                return;
            }
        }

        if (_networkService.LaunchVpnClient(out var error, Config.VpnExeCandidates))
        {
            StatusMessage = "VPN клиент запущен.";
            _logger.Log("VPN клиент запущен.");
        }
        else
        {
            StatusMessage = error;
            _logger.Log(error, "WARN");
        }
    }

    [RelayCommand]
    private void InstallSelectedVpn()
    {
        if (SelectedVpn == null)
        {
            StatusMessage = "Выберите VPN программу из списка.";
            return;
        }

        var appRoot = AppDomain.CurrentDomain.BaseDirectory;
        _logger.Log($"Запуск установки {SelectedVpn.Name}...");
        if (_networkService.InstallVpn(SelectedVpn, appRoot, out var error))
        {
            StatusMessage = $"Запущен установщик {SelectedVpn.Name}. Следуйте инструкциям установщика Windows.";
            _logger.Log($"Установщик {SelectedVpn.Name} запущен.");
        }
        else
        {
            StatusMessage = error;
            _logger.Log(error, "ERROR");
        }
    }

    [RelayCommand]
    private void CopyAddress()
    {
        if (!string.IsNullOrEmpty(ShareAddress))
        {
            var package = new DataPackage();
            package.SetText(ShareAddress);
            Clipboard.SetContent(package);
            StatusMessage = $"Адрес {ShareAddress} скопирован в буфер обмена!";
            _logger.Log($"Скопирован адрес для друга: {ShareAddress}");
        }
    }

    [RelayCommand]
    private void ShareWithFriend()
    {
        var ip = !string.IsNullOrEmpty(VpnIpAddress) ? VpnIpAddress : "127.0.0.1";
        var port = ServerPort > 0 ? ServerPort : 4499;
        var sName = string.IsNullOrWhiteSpace(ServerName) ? "GTA 5 Coop Server" : ServerName.Trim();
        var vpn = SelectedAdapter?.IsVpn == true ? SelectedAdapter.VpnType : (SelectedAdapter?.AdapterType ?? "VPN / LAN");

        var link = _protocolService.CreateDeepLink(ip, port, sName, vpn);
        DeepLinkUrl = link;

        var message =
$@"🎮 Приглашение в GTA V (RageCoop)!
Сервер: {sName}
Адрес: {ip}:{port}
Сеть / VPN: {vpn}

Быстрое подключение (кликните, если установлен лаунчер):
{link}

Или вставьте адрес во вкладке «Игрок»:
{ip}:{port}";

        var package = new DataPackage();
        package.SetText(message);
        Clipboard.SetContent(package);

        StatusMessage = "Ссылка и приглашение ragecoop:// скопированы в буфер обмена!";
        _logger.Log($"Сформировано приглашение со ссылкой: {link}");
    }

    [RelayCommand]
    private void OpenClaimUrl()
    {
        if (!string.IsNullOrEmpty(ClaimUrl))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = ClaimUrl,
                    UseShellExecute = true
                });
                _logger.Log($"Открыта ссылка привязки Playit в браузере: {ClaimUrl}");
            }
            catch (Exception ex)
            {
                StatusMessage = $"Не удалось открыть браузер: {ex.Message}";
                _logger.Log(StatusMessage, "ERROR");
            }
        }
    }

    public void SetGamePath(string path)
    {
        GamePath = path;
        IsGamePathValid = _gameService.IsValidGamePath(path);
        Config.SelectedGamePath = path;
        Config.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json"));
    }
}
