using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using Microsoft.Win32;

namespace GTA5RageCoopLauncher.Services;

public class DeepLinkInfo
{
    public string HostIp { get; set; } = "";
    public int Port { get; set; } = 4499;
    public string ServerName { get; set; } = "GTA 5 Coop Server";
    public string VpnName { get; set; } = "VPN / LAN";
    public string RawUri { get; set; } = "";

    public string FullAddress => $"{HostIp}:{Port}";
}

public interface IProtocolService
{
    bool RegisterRageCoopProtocol(string exePath);
    bool IsProtocolRegistered();
    DeepLinkInfo? ParseDeepLink(string uriString);
    string CreateDeepLink(string ip, int port, string serverName, string vpnName);
}

public class ProtocolService : IProtocolService
{
    public const string UriScheme = "ragecoop";
    private const string RegistryKeyPath = @"Software\Classes\ragecoop";

    public bool RegisterRageCoopProtocol(string exePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                return false;
            }

            using var key = Registry.CurrentUser.CreateSubKey(RegistryKeyPath, true);
            if (key == null) return false;

            key.SetValue("", "URL:RageCoop Protocol");
            key.SetValue("URL Protocol", "");

            using var iconKey = key.CreateSubKey("DefaultIcon", true);
            iconKey?.SetValue("", $"\"{exePath}\",0");

            using var cmdKey = key.CreateSubKey(@"shell\open\command", true);
            cmdKey?.SetValue("", $"\"{exePath}\" \"%1\"");

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool IsProtocolRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath);
            return key != null && key.GetValue("URL Protocol") != null;
        }
        catch
        {
            return false;
        }
    }

    public string CreateDeepLink(string ip, int port, string serverName, string vpnName)
    {
        var cleanIp = (ip ?? "").Trim();
        var safePort = port is >= 1 and <= 65535 ? port : 4499;
        var encodedName = Uri.EscapeDataString(string.IsNullOrWhiteSpace(serverName) ? "GTA 5 Coop Server" : serverName.Trim());
        var encodedVpn = Uri.EscapeDataString(string.IsNullOrWhiteSpace(vpnName) ? "VPN / LAN" : vpnName.Trim());

        return $"{UriScheme}://connect?ip={cleanIp}&port={safePort}&name={encodedName}&vpn={encodedVpn}";
    }

    public DeepLinkInfo? ParseDeepLink(string uriString)
    {
        if (string.IsNullOrWhiteSpace(uriString)) return null;

        var raw = uriString.Trim().Trim('"', '\'');
        if (!raw.StartsWith($"{UriScheme}://", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var qIndex = raw.IndexOf('?');
            if (qIndex == -1 || qIndex >= raw.Length - 1)
            {
                return null;
            }

            var query = raw.Substring(qIndex + 1);
            var queryParams = ParseQueryString(query);

            if (!queryParams.TryGetValue("ip", out var ip) || string.IsNullOrWhiteSpace(ip))
            {
                return null;
            }

            var port = 4499;
            if (queryParams.TryGetValue("port", out var portStr) && int.TryParse(portStr, out var parsedPort))
            {
                if (parsedPort is >= 1 and <= 65535)
                {
                    port = parsedPort;
                }
            }

            var name = "GTA 5 Coop Server";
            if (queryParams.TryGetValue("name", out var parsedName) && !string.IsNullOrWhiteSpace(parsedName))
            {
                name = parsedName;
            }

            var vpn = "VPN / LAN";
            if (queryParams.TryGetValue("vpn", out var parsedVpn) && !string.IsNullOrWhiteSpace(parsedVpn))
            {
                vpn = parsedVpn;
            }

            return new DeepLinkInfo
            {
                HostIp = ip.Trim(),
                Port = port,
                ServerName = name.Trim(),
                VpnName = vpn.Trim(),
                RawUri = raw
            };
        }
        catch
        {
            return null;
        }
    }

    private static Dictionary<string, string> ParseQueryString(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pairs = query.Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (var pair in pairs)
        {
            var kv = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(kv[0]).Trim();
            var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]).Trim() : "";
            result[key] = value;
        }
        return result;
    }
}
