using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTA5RageCoopLauncher.Models;

public class LauncherConfig
{
    public string TunnelBackend { get; set; } = "vpn_lan";
    public int DefaultPort { get; set; } = 4499;
    public string DefaultPlayerAddress { get; set; } = "";
    public string SelectedGamePath { get; set; } = "";
    public NavigationStyle NavigationStyle { get; set; } = NavigationStyle.Sidebar;
    public string Theme { get; set; } = "Dark";
    public BackgroundEffectType BackgroundEffect { get; set; } = BackgroundEffectType.MicaAlt;
    public double BackgroundDimming { get; set; } = 0.60;

    public string InGameMenuKey { get; set; } = "F9";
    public bool InGameFlipMenu { get; set; } = false;
    public string InGameThemePreset { get; set; } = "Default";
    public string InGameAccentColor { get; set; } = "#00FFCC";
    public double InGameBackgroundOpacity { get; set; } = 0.85;
    public string InGameFontSize { get; set; } = "Medium";

    public List<string> GameExeCandidates { get; set; } = new()
    {
        "PlayGTAV.exe",
        "GTA5.exe"
    };

    public string ServerExe { get; set; } = "server/RageCoop.Server.exe";
    public string ClientSettings { get; set; } = "scripts/RageCoop/Data/RageCoop.Client.Settings.xml";

    public List<string> ClientSettingsCandidates { get; set; } = new()
    {
        "scripts/Data/RageCoop.Client.Settings.xml",
        "scripts/RageCoop/Data/RageCoop.Client.Settings.xml"
    };

    public List<string> VpnExeCandidates { get; set; } = new()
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

    public List<string> VpnAdapterKeywords { get; set; } = new()
    {
        "wireguard",
        "amnezia",
        "tailscale",
        "zerotier",
        "nebula",
        "openvpn",
        "softether",
        "wintun",
        "tap-windows",
        "radmin",
        "hamachi"
    };

    public List<string> PlayitExeCandidates { get; set; } = new()
    {
        "playit.exe",
        "playit-agent.exe",
        "playit-cli.exe"
    };

    public List<string> ScriptHookVZipCandidates { get; set; } = new()
    {
        "ScriptHookV.zip",
        "ScriptHookV_*.zip",
        "script-hook-v-*.zip"
    };

    public List<string> ScriptHookVDotNetZipCandidates { get; set; } = new()
    {
        "ScriptHookVDotNetEnhanced-v1.1.0.5.zip",
        "ScriptHookVDotNetEnhanced.zip",
        "ScriptHookVDotNet.zip",
        "ScriptHookVDotNet*.zip"
    };

    public List<string> ClientZipCandidates { get; set; } = new()
    {
        "RageCoop.Client.zip",
        "*RageCoop*.Client*.zip"
    };

    public List<string> ServerZipCandidates { get; set; } = new()
    {
        "RageCoop.Server-win-x64.zip",
        "RageCoop.Server.zip",
        "*RageCoop*.Server*.zip"
    };

    public List<string> RageCoopPlusZipCandidates { get; set; } = new()
    {
        "RageCoopPlus.zip",
        "RageCoop+.zip",
        "*RageCoop+*.zip",
        "*RageCoopPlus*.zip"
    };

    public static LauncherConfig Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<LauncherConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                });
                if (config != null) return config;
            }
        }
        catch
        {
            // Fallback to default
        }
        return new LauncherConfig();
    }

    public void Save(string path)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(path, json);
        }
        catch
        {
            // Ignore write errors
        }
    }
}
