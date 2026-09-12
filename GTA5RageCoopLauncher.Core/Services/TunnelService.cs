using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace GTA5RageCoopLauncher.Services;

public interface ITunnelService
{
    bool IsRunning { get; }
    string? PublicAddress { get; }
    string? ClaimUrl { get; }
    event Action<string>? PublicAddressFound;
    event Action<string>? ClaimUrlFound;
    event Action<string>? TunnelOutput;
    bool StartPlayit(string appRoot, int localPort, out string error);
    void StopTunnel();
}

public class TunnelService : ITunnelService
{
    private Process? _process;
    public bool IsRunning => _process != null && !_process.HasExited;
    public string? PublicAddress { get; private set; }
    public string? ClaimUrl { get; private set; }

    public event Action<string>? PublicAddressFound;
    public event Action<string>? ClaimUrlFound;
    public event Action<string>? TunnelOutput;

    private static readonly Regex ClaimUrlRegex = new(@"https?://[^\s""']*playit\.gg/[^\s""']+", RegexOptions.Compiled);
    private static readonly Regex[] AddressPatterns =
    {
        new(@"(?:(?:tcp|udp)://)?(?<host>(?:[A-Za-z0-9][A-Za-z0-9.-]*\.[A-Za-z]{2,}|(?:\d{1,3}\.){3}\d{1,3}))(?::|%3A)(?<port>\d{1,5})", RegexOptions.Compiled),
        new(@"(?<host>(?:[A-Za-z0-9][A-Za-z0-9.-]*\.[A-Za-z]{2,}|(?:\d{1,3}\.){3}\d{1,3}))[\s\S]{0,100}?\bport\b\s*[:=]?\s*(?<port>\d{1,5})", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"(?<host>(?:[A-Za-z0-9][A-Za-z0-9.-]*\.[A-Za-z]{2,}|(?:\d{1,3}\.){3}\d{1,3}))\s+(?<port>\d{1,5})", RegexOptions.Compiled)
    };

    public bool StartPlayit(string appRoot, int localPort, out string error)
    {
        error = string.Empty;
        StopTunnel();

        var candidates = new[] { "playit.exe", "playit-agent.exe", "playit-cli.exe" };
        string? playitExe = null;

        var searchDirs = new[]
        {
            appRoot,
            Path.Combine(appRoot, "Assets", "VpnInstallers"),
            Directory.GetCurrentDirectory(),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "VpnInstallers")
        };

        foreach (var dir in searchDirs)
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var c in candidates)
            {
                var p = Path.Combine(dir, c);
                if (File.Exists(p)) { playitExe = p; break; }
            }
            if (playitExe != null) break;
        }

        if (playitExe == null)
        {
            error = "Файл playit.exe не найден. Скачайте Playit для Windows и положите рядом с программой.";
            return false;
        }

        // Write config
        var configPath = Path.Combine(appRoot, "playit_ragecoop.toml");
        var configContent = $"agent_name = \"GTA5 RAGECOOP Launcher\"\n" +
                            $"secret_path = \"./playit.secret\"\n\n" +
                            $"[[tunnels]]\n" +
                            $"name = \"ragecoop\"\n" +
                            $"proto = \"udp\"\n" +
                            $"port_count = 1\n" +
                            $"local = {localPort}\n";
        File.WriteAllText(configPath, configContent);

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = playitExe,
                Arguments = $"launch \"{configPath}\"",
                WorkingDirectory = appRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            _process = new Process { StartInfo = psi };
            _process.OutputDataReceived += (_, e) => ProcessOutput(e.Data);
            _process.ErrorDataReceived += (_, e) => ProcessOutput(e.Data);

            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка запуска Playit туннеля: {ex.Message}";
            return false;
        }
    }

    private void ProcessOutput(string? data)
    {
        if (string.IsNullOrWhiteSpace(data)) return;

        TunnelOutput?.Invoke(data);

        // Claim url search
        var claimMatch = ClaimUrlRegex.Match(data);
        if (claimMatch.Success && ClaimUrl == null)
        {
            ClaimUrl = claimMatch.Value;
            ClaimUrlFound?.Invoke(ClaimUrl);
        }

        // Public address search
        if (PublicAddress == null)
        {
            foreach (var pattern in AddressPatterns)
            {
                var match = pattern.Match(data);
                if (match.Success)
                {
                    var host = match.Groups["host"].Value;
                    var port = match.Groups["port"].Value;

                    if (!IsLocalHost(host))
                    {
                        PublicAddress = $"{host}:{port}";
                        PublicAddressFound?.Invoke(PublicAddress);
                        break;
                    }
                }
            }
        }
    }

    private static bool IsLocalHost(string host)
    {
        var lower = host.ToLowerInvariant();
        if (lower is "localhost" or "localhost.localdomain" or "127.0.0.1") return true;
        if (IPAddress.TryParse(lower, out var ip))
        {
            return IPAddress.IsLoopback(ip) || ip.ToString().StartsWith("192.168.") || ip.ToString().StartsWith("10.");
        }
        return false;
    }

    public void StopTunnel()
    {
        if (_process != null)
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(true);
                    _process.WaitForExit(3000);
                }
            }
            catch { }
            finally
            {
                _process.Dispose();
                _process = null;
            }
        }
        PublicAddress = null;
        ClaimUrl = null;
    }
}
