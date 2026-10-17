using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace GTA5RageCoopLauncher.Services;

public interface IGameService
{
    string? DetectGamePath();
    bool IsValidGamePath(string? path);
    string? GetGameExecutable(string gamePath);
    bool IsPiratedCopy(string gamePath);
    string? GetGameVersion(string gamePath);
    bool LaunchGame(string gamePath, out string error, string? customArgs = null);
}

public class GameService : IGameService
{
    private static readonly string[] KnownCrackFiles =
    {
        "steam_emu.ini",
        "steam_interfaces.txt",
        "3dmgame.ini",
        "3dmgame.dll",
        "codex.ini",
        "steam_api64.cdx",
        "emp.dll"
    };

    public string? DetectGamePath()
    {
        // 1. Registry checks (Rockstar / Steam / Epic)
        try
        {
            var keys = new[]
            {
                @"SOFTWARE\WOW6432Node\Rockstar Games\Grand Theft Auto V",
                @"SOFTWARE\Rockstar Games\Grand Theft Auto V",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 271590"
            };

            foreach (var keyPath in keys)
            {
                using var key = Registry.LocalMachine.OpenSubKey(keyPath);
                if (key != null)
                {
                    var installFolder = key.GetValue("InstallFolder") as string ?? key.GetValue("InstallLocation") as string;
                    if (!string.IsNullOrEmpty(installFolder) && IsValidGamePath(installFolder))
                    {
                        return installFolder;
                    }
                }
            }
        }
        catch
        {
            // Ignore registry errors
        }

        // 2. Common drive paths
        var drives = new[] { "C", "D", "E", "F", "G" };
        var subPaths = new[]
        {
            @"SteamLibrary\steamapps\common\Grand Theft Auto V",
            @"Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V",
            @"Program Files\Epic Games\GTAV",
            @"Games\Grand Theft Auto V",
            @"Games\GTA5",
            @"Rockstar Games\Grand Theft Auto V"
        };

        foreach (var drive in drives)
        {
            foreach (var sub in subPaths)
            {
                var full = $@"{drive}:\{sub}";
                if (IsValidGamePath(full))
                {
                    return full;
                }
            }
        }

        return null;
    }

    public bool IsValidGamePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return false;
        }

        return File.Exists(Path.Combine(path, "GTA5.exe")) || File.Exists(Path.Combine(path, "PlayGTAV.exe"));
    }

    public bool IsPiratedCopy(string gamePath)
    {
        if (!IsValidGamePath(gamePath)) return false;

        foreach (var file in KnownCrackFiles)
        {
            if (File.Exists(Path.Combine(gamePath, file)))
            {
                return true;
            }
        }

        // Goldberg Steam Emu folder check
        if (Directory.Exists(Path.Combine(gamePath, "SteamSettings")) ||
            Directory.Exists(Path.Combine(gamePath, "Goldberg Steam Emu Saves")))
        {
            return true;
        }

        // If PlayGTAV.exe is absent, it's almost certainly a pirated repack
        if (!File.Exists(Path.Combine(gamePath, "PlayGTAV.exe")) && File.Exists(Path.Combine(gamePath, "GTA5.exe")))
        {
            return true;
        }

        return false;
    }

    public string? GetGameVersion(string gamePath)
    {
        if (!IsValidGamePath(gamePath)) return null;

        var gta5Exe = Path.Combine(gamePath, "GTA5.exe");
        if (File.Exists(gta5Exe))
        {
            try
            {
                var info = FileVersionInfo.GetVersionInfo(gta5Exe);
                if (!string.IsNullOrEmpty(info.FileVersion))
                {
                    return info.FileVersion;
                }
                if (!string.IsNullOrEmpty(info.ProductVersion))
                {
                    return info.ProductVersion;
                }
            }
            catch
            {
                // Fallback
            }
        }

        return null;
    }

    public string? GetGameExecutable(string gamePath)
    {
        if (!IsValidGamePath(gamePath)) return null;

        var gta5 = Path.Combine(gamePath, "GTA5.exe");
        var playGta = Path.Combine(gamePath, "PlayGTAV.exe");

        // On pirated copies, always prioritize GTA5.exe directly to prevent Social Club crash
        if (IsPiratedCopy(gamePath))
        {
            if (File.Exists(gta5)) return gta5;
            if (File.Exists(playGta)) return playGta;
        }

        // On official releases, PlayGTAV.exe launches launcher integration
        if (File.Exists(playGta)) return playGta;
        if (File.Exists(gta5)) return gta5;

        return null;
    }

    public bool LaunchGame(string gamePath, out string error, string? customArgs = null)
    {
        error = string.Empty;
        var exe = GetGameExecutable(gamePath);
        if (exe == null)
        {
            error = "Исполняемый файл GTA V (GTA5.exe / PlayGTAV.exe) не найден в выбранной папке.";
            return false;
        }

        try
        {
            // Prepare commandline arguments for offline coop and BattlEye bypass
            var defaultArgs = "-nobattleye -noBE -scOfflineOnly -StraightIntoFreemode";
            var finalArgs = string.IsNullOrWhiteSpace(customArgs) ? defaultArgs : $"{defaultArgs} {customArgs}".Trim();

            // Also guarantee commandline.txt exists in game folder
            try
            {
                var cmdFile = Path.Combine(gamePath, "commandline.txt");
                if (!File.Exists(cmdFile))
                {
                    File.WriteAllText(cmdFile, "-nobattleye\n-noBE\n-scOfflineOnly\n-StraightIntoFreemode\n");
                }
            }
            catch
            {
                // Non-critical if folder is read-only
            }

            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = finalArgs,
                WorkingDirectory = gamePath,
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка запуска игры: {ex.Message}";
            return false;
        }
    }
}
