using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using GTA5RageCoopLauncher.Models;

namespace GTA5RageCoopLauncher.Services;

public interface INetworkService
{
    List<NetworkAdapterInfo> GetNetworkAdapters(IEnumerable<string>? keywords = null);
    (string AdapterName, string IpAddress)? GetActiveVpnIp(IEnumerable<string>? keywords = null);
    string? FindVpnExecutable(IEnumerable<string>? candidates = null);
    bool LaunchVpnClient(out string error, IEnumerable<string>? candidates = null);
    List<VpnClientPackage> GetSupportedVpns(string? appRoot = null);
    bool InstallVpn(VpnClientPackage vpn, string? appRoot, out string error);
    bool LaunchSpecificVpn(VpnClientPackage vpn, out string error);
}

public class NetworkService : INetworkService
{
    private static readonly string[] DefaultVpnKeywords =
    {
        "wireguard", "amnezia", "tailscale", "zerotier", "nebula",
        "openvpn", "softether", "wintun", "tap-windows", "radmin", "hamachi"
    };

    private static readonly string[] DefaultVpnCandidates =
    {
        @"C:\Program Files\WireGuard\wireguard.exe",
        @"C:\Program Files\OpenVPN Connect\OpenVPNConnect.exe",
        @"C:\Program Files\Tailscale\tailscale-ipn.exe",
        @"C:\Program Files (x86)\ZeroTier\One\zerotier_desktop_ui.exe",
        @"C:\Program Files (x86)\Radmin VPN\RvRvpnGui.exe",
        @"C:\Program Files\Radmin VPN\RvRvpnGui.exe",
        "wireguard.exe",
        "OpenVPNConnect.exe",
        "tailscale-ipn.exe",
        "zerotier_desktop_ui.exe",
        "RvRvpnGui.exe"
    };

    public static (bool IsVpn, string VpnType, string FriendlyType) ClassifyAdapter(string name, string desc, NetworkInterfaceType niType)
    {
        var text = (name + " " + desc).ToLowerInvariant();

        if (text.Contains("radmin"))
            return (true, "Radmin VPN", "VPN");
        if (text.Contains("hamachi"))
            return (true, "Hamachi", "VPN");
        if (text.Contains("zerotier"))
            return (true, "ZeroTier", "VPN");
        if (text.Contains("wireguard"))
            return (true, "WireGuard", "VPN");
        if (text.Contains("tailscale"))
            return (true, "Tailscale", "VPN");
        if (text.Contains("openvpn"))
            return (true, "OpenVPN", "VPN");
        if (text.Contains("amnezia"))
            return (true, "Amnezia", "VPN");
        if (text.Contains("wintun") || text.Contains("tap-windows"))
            return (true, "Virtual VPN", "VPN");

        if (niType == NetworkInterfaceType.Wireless80211)
            return (false, "", "Wi-Fi");
        if (niType == NetworkInterfaceType.Ethernet)
            return (false, "", "Ethernet LAN");

        return (false, "", niType.ToString());
    }

    public List<NetworkAdapterInfo> GetNetworkAdapters(IEnumerable<string>? keywords = null)
    {
        var keys = (keywords ?? DefaultVpnKeywords).Select(k => k.ToLowerInvariant()).ToList();
        var result = new List<NetworkAdapterInfo>();

        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            foreach (var ni in interfaces)
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;

                var ipProps = ni.GetIPProperties();
                var ipv4 = ipProps.UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork &&
                                         !IPAddress.IsLoopback(a.Address) &&
                                         !a.Address.ToString().StartsWith("169.254."))?.Address.ToString();

                if (string.IsNullOrEmpty(ipv4)) continue;

                var name = ni.Name;
                var desc = ni.Description;
                var (isVpn, vpnType, friendlyType) = ClassifyAdapter(name, desc, ni.NetworkInterfaceType);

                if (!isVpn && keys.Any(k => name.ToLowerInvariant().Contains(k) || desc.ToLowerInvariant().Contains(k)))
                {
                    isVpn = true;
                    vpnType = "Custom VPN";
                    friendlyType = "VPN";
                }

                result.Add(new NetworkAdapterInfo
                {
                    Name = name,
                    Description = desc,
                    IpAddress = ipv4,
                    IsVpn = isVpn,
                    VpnType = vpnType,
                    AdapterType = friendlyType
                });
            }
        }
        catch
        {
            // Fallback to ipconfig
        }

        // Order: VPNs first, then Ethernet LAN, then Wi-Fi, then others
        return result
            .OrderByDescending(a => a.IsVpn)
            .ThenBy(a => a.AdapterType == "Ethernet LAN" ? 0 : a.AdapterType == "Wi-Fi" ? 1 : 2)
            .ToList();
    }

    public (string AdapterName, string IpAddress)? GetActiveVpnIp(IEnumerable<string>? keywords = null)
    {
        var adapters = GetNetworkAdapters(keywords);
        var vpn = adapters.FirstOrDefault(a => a.IsVpn);
        if (vpn != null)
        {
            return (vpn.Name, vpn.IpAddress);
        }

        // Secondary fallback to parsing ipconfig directly
        return ParseVpnFromIpconfig(keywords ?? DefaultVpnKeywords);
    }

    private (string AdapterName, string IpAddress)? ParseVpnFromIpconfig(IEnumerable<string> keywords)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "ipconfig",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return null;

            var output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            var keys = keywords.Select(k => k.ToLowerInvariant()).ToList();
            string? currentAdapter = null;
            int? currentRank = null;
            var matches = new List<(int Rank, int Order, string Name, string Ip)>();
            int order = 0;

            var lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                if (!char.IsWhiteSpace(rawLine[0]) && line.EndsWith(":"))
                {
                    currentAdapter = line.Substring(0, line.Length - 1);
                    var lower = currentAdapter.ToLowerInvariant();
                    currentRank = null;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        if (lower.Contains(keys[i]))
                        {
                            currentRank = i;
                            break;
                        }
                    }
                    continue;
                }

                if (currentAdapter == null || currentRank == null) continue;
                if (!line.ToLowerInvariant().Contains("ipv4")) continue;

                var match = Regex.Match(line, @"(\d{1,3}(?:\.\d{1,3}){3})");
                if (match.Success)
                {
                    var ip = match.Groups[1].Value;
                    if (IPAddress.TryParse(ip, out var parsedIp) && !IPAddress.IsLoopback(parsedIp))
                    {
                        matches.Add((currentRank.Value, order++, currentAdapter, ip));
                    }
                }
            }

            if (matches.Count > 0)
            {
                var best = matches.OrderBy(m => m.Rank).ThenBy(m => m.Order).First();
                return (best.Name, best.Ip);
            }
        }
        catch
        {
            // Ignore
        }

        return null;
    }

    public string? FindVpnExecutable(IEnumerable<string>? candidates = null)
    {
        var list = (candidates ?? DefaultVpnCandidates).ToList();
        foreach (var c in list)
        {
            if (Path.IsPathRooted(c) && File.Exists(c))
            {
                return c;
            }
            // Check in PATH or common folders
            var fileName = Path.GetFileName(c);
            var progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var progFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            foreach (var root in new[] { progFiles, progFilesX86 })
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;

                try
                {
                    var options = new EnumerationOptions
                    {
                        IgnoreInaccessible = true,
                        RecurseSubdirectories = true,
                        MaxRecursionDepth = 3
                    };
                    var sub = Directory.GetFiles(root, fileName, options).FirstOrDefault();
                    if (sub != null) return sub;
                }
                catch
                {
                    // Ignore search errors for protected folders
                }
            }
        }
        return null;
    }

    public bool LaunchVpnClient(out string error, IEnumerable<string>? candidates = null)
    {
        error = string.Empty;
        var exe = FindVpnExecutable(candidates);
        if (exe == null)
        {
            error = "VPN-клиент не найден. Установите WireGuard, Radmin VPN или другой VPN, затем нажмите снова.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            error = $"Не удалось запустить VPN: {ex.Message}";
            return false;
        }
    }

    public List<VpnClientPackage> GetSupportedVpns(string? appRoot = null)
    {
        var root = appRoot ?? AppDomain.CurrentDomain.BaseDirectory;
        var searchDirs = new[]
        {
            Path.Combine(root, "Assets", "VpnInstallers"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "VpnInstallers"),
            Path.Combine(root, "VpnInstallers")
        };

        var list = new List<VpnClientPackage>
        {
            new()
            {
                Id = "radmin",
                Name = "Radmin VPN",
                Description = "Бесплатная виртуальная сеть для игр без белого IP и проброса портов (рекомендуется для GTA V).",
                InstallerFileName = "Radmin_VPN_Setup.exe",
                InstalledProcessName = "RvRvpnGui",
                InstalledExeCandidates = new[]
                {
                    @"C:\Program Files (x86)\Radmin VPN\RvRvpnGui.exe",
                    @"C:\Program Files\Radmin VPN\RvRvpnGui.exe"
                },
                DownloadUrl = "https://download.radmin-vpn.com/download/files/Radmin_VPN_1.4.4642.1.exe",
                WebSiteUrl = "https://www.radmin-vpn.com/"
            },
            new()
            {
                Id = "wireguard",
                Name = "WireGuard",
                Description = "Сверхбыстрый современный протокол VPN для защищенных прямых P2P туннелей.",
                InstallerFileName = "WireGuard_Setup.exe",
                InstalledProcessName = "wireguard",
                InstalledExeCandidates = new[]
                {
                    @"C:\Program Files\WireGuard\wireguard.exe"
                },
                DownloadUrl = "https://download.wireguard.com/windows-client/wireguard-installer.exe",
                WebSiteUrl = "https://www.wireguard.com/"
            },
            new()
            {
                Id = "zerotier",
                Name = "ZeroTier One",
                Description = "Глобальная виртуальная Ethernet-сеть для соединения любых устройств напрямую.",
                InstallerFileName = "ZeroTier_One.msi",
                InstalledProcessName = "zerotier_desktop_ui",
                InstalledExeCandidates = new[]
                {
                    @"C:\Program Files (x86)\ZeroTier\One\zerotier_desktop_ui.exe",
                    @"C:\Program Files\ZeroTier\One\zerotier_desktop_ui.exe"
                },
                DownloadUrl = "https://download.zerotier.com/dist/ZeroTier%20One.msi",
                WebSiteUrl = "https://www.zerotier.com/"
            },
            new()
            {
                Id = "tailscale",
                Name = "Tailscale",
                Description = "Простая и быстрая mesh-сеть на базе WireGuard с авторизацией в один клик.",
                InstallerFileName = "Tailscale_Setup.exe",
                InstalledProcessName = "tailscale-ipn",
                InstalledExeCandidates = new[]
                {
                    @"C:\Program Files\Tailscale\tailscale-ipn.exe"
                },
                DownloadUrl = "https://pkgs.tailscale.com/stable/tailscale-setup-latest.exe",
                WebSiteUrl = "https://tailscale.com/"
            }
        };

        foreach (var vpn in list)
        {
            vpn.IsInstalled = vpn.InstalledExeCandidates.Any(File.Exists) ||
                              Process.GetProcessesByName(vpn.InstalledProcessName).Length > 0;

            vpn.IsInstallerAvailable = searchDirs.Any(d =>
                Directory.Exists(d) && File.Exists(Path.Combine(d, vpn.InstallerFileName)));
        }

        return list;
    }

    public bool InstallVpn(VpnClientPackage vpn, string? appRoot, out string error)
    {
        error = string.Empty;
        var root = appRoot ?? AppDomain.CurrentDomain.BaseDirectory;
        var searchDirs = new[]
        {
            Path.Combine(root, "Assets", "VpnInstallers"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "VpnInstallers"),
            Path.Combine(root, "VpnInstallers")
        };

        string? installerPath = null;
        foreach (var dir in searchDirs)
        {
            if (!Directory.Exists(dir)) continue;
            var candidate = Path.Combine(dir, vpn.InstallerFileName);
            if (File.Exists(candidate))
            {
                installerPath = candidate;
                break;
            }
        }

        if (installerPath == null)
        {
            // Try downloading if missing
            try
            {
                var targetDir = Path.Combine(root, "Assets", "VpnInstallers");
                Directory.CreateDirectory(targetDir);
                var targetPath = Path.Combine(targetDir, vpn.InstallerFileName);

                using var client = new System.Net.Http.HttpClient();
                var bytes = client.GetByteArrayAsync(vpn.DownloadUrl).GetAwaiter().GetResult();
                File.WriteAllBytes(targetPath, bytes);
                installerPath = targetPath;
            }
            catch (Exception ex)
            {
                error = $"Установочный файл {vpn.InstallerFileName} не найден, и загрузка не удалась: {ex.Message}";
                return false;
            }
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                UseShellExecute = true,
                Verb = "runas"
            });
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка запуска установщика {vpn.Name}: {ex.Message}";
            return false;
        }
    }

    public bool LaunchSpecificVpn(VpnClientPackage vpn, out string error)
    {
        error = string.Empty;
        var exe = vpn.InstalledExeCandidates.FirstOrDefault(File.Exists);
        if (exe == null)
        {
            error = $"{vpn.Name} не установлен. Нажмите «Установить» для инсталляции.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            error = $"Не удалось запустить {vpn.Name}: {ex.Message}";
            return false;
        }
    }
}
