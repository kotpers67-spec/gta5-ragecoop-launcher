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
    bool LaunchGame(string gamePath, out string error);
}

public class GameService : IGameService
{
    private readonly string[] _exeCandidates = { "PlayGTAV.exe", "GTA5.exe" };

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

        foreach (var candidate in _exeCandidates)
        {
            if (File.Exists(Path.Combine(path, candidate)))
            {
                return true;
            }
        }

        return false;
    }

    public string? GetGameExecutable(string gamePath)
    {
        if (!IsValidGamePath(gamePath)) return null;

        foreach (var candidate in _exeCandidates)
        {
            var file = Path.Combine(gamePath, candidate);
            if (File.Exists(file))
            {
                return file;
            }
        }

        return null;
    }

    public bool LaunchGame(string gamePath, out string error)
    {
        error = string.Empty;
        var exe = GetGameExecutable(gamePath);
        if (exe == null)
        {
            error = "Исполняемый файл GTA V (PlayGTAV.exe / GTA5.exe) не найден в выбранной папке.";
            return false;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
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
