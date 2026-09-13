using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using GTA5RageCoopLauncher.Models;

namespace GTA5RageCoopLauncher.Services;

public interface IModService
{
    List<ModComponentInfo> CheckModComponents(string gamePath);
    bool AreModLoadersInstalled(string gamePath, out List<string> missing);
    bool IsRageCoopClientInstalled(string gamePath);
    bool IsRageCoopServerInstalled(string appRoot);
    string NormalizeAddress(string raw);
    string? FindClientSettings(string gamePath);
    InGameMenuSettings ReadInGameMenuSettings(string gamePath);
    string? UpdateInGameMenuSettings(string gamePath, InGameMenuSettings menuSettings);
    string? UpdateClientSettings(string gamePath, string address);
    string? UpdateClientSettings(string gamePath, string address, InGameMenuSettings? menuSettings);
    int ReadServerPort(string serverSettingsPath, int defaultPort = 4499);
    List<string> InstallModLoadersFromAdjacentZips(string gamePath, string searchDir);
    List<string> InstallRageCoopFromAdjacentZips(string gamePath, string appRoot, string searchDir);
    void ExtractZip(string zipPath, string destination);
    string? GetEmbeddedModsDirectory();
    List<string> InstallAllEmbeddedMods(string gamePath);
    List<string> ResetToFactoryDefaults(string gamePath);
    List<string> UnloadAllModsFromGame(string gamePath, bool createBackup = true);
    System.Threading.Tasks.Task<List<ModUpdateInfo>> CheckOnlineUpdatesAsync();
}

public class ModService : IModService
{
    public static readonly string[] ScriptHookVRequiredFiles =
    {
        "ScriptHookV.dll", "dinput8.dll", "xinput1_4.dll", "args.txt"
    };

    public static readonly string[] ScriptHookVDotNetRequiredFiles =
    {
        "ScriptHookVDotNet.asi", "ScriptHookVDotNet2.dll", "ScriptHookVDotNet3.dll", "MinHook.x64.dll"
    };

    public static readonly string[] RageCoopClientDllCandidates =
    {
        Path.Combine("scripts", "RageCoop.Client.dll"),
        Path.Combine("scripts", "RageCoop", "RageCoop.Client.dll")
    };

    public static readonly string[] ClientSettingsCandidates =
    {
        Path.Combine("scripts", "Data", "RageCoop.Client.Settings.xml"),
        Path.Combine("scripts", "RageCoop", "Data", "RageCoop.Client.Settings.xml")
    };

    public List<ModComponentInfo> CheckModComponents(string gamePath)
    {
        var list = new List<ModComponentInfo>();
        var valid = Directory.Exists(gamePath);

        // 1. Script Hook V
        var shvFiles = ScriptHookVRequiredFiles.Select(f => valid && File.Exists(Path.Combine(gamePath, f))).ToList();
        var shvInstalled = shvFiles.All(x => x);
        list.Add(new ModComponentInfo
        {
            Name = "Script Hook V",
            Description = "Базовый загрузчик нативных скриптов (ScriptHookV.dll, dinput8.dll).",
            IsInstalled = shvInstalled,
            DownloadUrl = "http://www.dev-c.com/gtav/scripthookv/",
            ExpectedFiles = ScriptHookVRequiredFiles.ToList()
        });

        // 2. ScriptHookVDotNet Enhanced
        var shvdnFiles = ScriptHookVDotNetRequiredFiles.Select(f => valid && File.Exists(Path.Combine(gamePath, f))).ToList();
        var shvdnInstalled = shvdnFiles.All(x => x);
        list.Add(new ModComponentInfo
        {
            Name = "ScriptHookVDotNet Enhanced",
            Description = "Загрузчик .NET скриптов в GTA V (ScriptHookVDotNet.asi, dll).",
            IsInstalled = shvdnInstalled,
            DownloadUrl = "https://github.com/scripthookvdotnet/scripthookvdotnet/releases",
            ExpectedFiles = ScriptHookVDotNetRequiredFiles.ToList()
        });

        // 3. RageCoop Client
        var clientInstalled = valid && RageCoopClientDllCandidates.Any(c => File.Exists(Path.Combine(gamePath, c)));
        list.Add(new ModComponentInfo
        {
            Name = "RageCoop Client",
            Description = "Клиентский мод для синхронизации и сетевой игры (scripts/RageCoop.Client.dll).",
            IsInstalled = clientInstalled,
            DownloadUrl = "https://github.com/RageCoop/RageCoop-Client/releases",
            ExpectedFiles = new List<string> { "scripts/RageCoop.Client.dll" }
        });

        // 4. RageCoop Server
        var appRoot = AppDomain.CurrentDomain.BaseDirectory;
        var serverInstalled = File.Exists(Path.Combine(appRoot, "server", "RageCoop.Server.exe")) ||
                              (valid && File.Exists(Path.Combine(gamePath, "server", "RageCoop.Server.exe")));
        list.Add(new ModComponentInfo
        {
            Name = "RageCoop Server",
            Description = "Серверный модуль для хостинга кооперативной игры (server/RageCoop.Server.exe).",
            IsInstalled = serverInstalled,
            DownloadUrl = "https://github.com/RageCoop/RageCoop-Server/releases",
            ExpectedFiles = new List<string> { "server/RageCoop.Server.exe" }
        });

        return list;
    }

    public bool AreModLoadersInstalled(string gamePath, out List<string> missing)
    {
        missing = new List<string>();
        if (!Directory.Exists(gamePath))
        {
            missing.Add("Папка игры не найдена");
            return false;
        }

        foreach (var file in ScriptHookVRequiredFiles)
        {
            if (!File.Exists(Path.Combine(gamePath, file)))
            {
                missing.Add(file);
            }
        }

        foreach (var file in ScriptHookVDotNetRequiredFiles)
        {
            if (!File.Exists(Path.Combine(gamePath, file)))
            {
                missing.Add(file);
            }
        }

        return missing.Count == 0;
    }

    public bool IsRageCoopClientInstalled(string gamePath)
    {
        if (!Directory.Exists(gamePath)) return false;
        return RageCoopClientDllCandidates.Any(c => File.Exists(Path.Combine(gamePath, c)));
    }

    public bool IsRageCoopServerInstalled(string appRoot)
    {
        return File.Exists(Path.Combine(appRoot, "server", "RageCoop.Server.exe"));
    }

    public string NormalizeAddress(string raw)
    {
        var value = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(value))
        {
            throw new ArgumentException("Вставьте адрес сервера в формате host:port.");
        }

        value = Regex.Replace(value, @"\s+", "");

        if (value.StartsWith("ragecoop://", StringComparison.OrdinalIgnoreCase))
        {
            var qIndex = value.IndexOf('?');
            if (qIndex != -1 && qIndex < value.Length - 1)
            {
                var q = value.Substring(qIndex + 1);
                var pairs = q.Split('&', StringSplitOptions.RemoveEmptyEntries);
                string? ipVal = null;
                string portVal = "4499";
                foreach (var pair in pairs)
                {
                    var kv = pair.Split('=', 2);
                    var k = Uri.UnescapeDataString(kv[0]).Trim().ToLowerInvariant();
                    var v = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]).Trim() : "";
                    if (k == "ip") ipVal = v;
                    else if (k == "port" && !string.IsNullOrEmpty(v)) portVal = v;
                }
                if (!string.IsNullOrEmpty(ipVal))
                {
                    return $"{ipVal}:{portVal}";
                }
            }
        }

        if (value.Contains("://"))
        {
            value = value.Split("://", 2)[1];
        }
        value = value.Split('/', 2)[0];
        value = value.Split('?', 2)[0];
        value = value.Split('#', 2)[0];

        string host;
        string portText;

        if (value.StartsWith("["))
        {
            var end = value.IndexOf(']');
            if (end == -1 || end + 1 >= value.Length || value[end + 1] != ':')
            {
                throw new ArgumentException("Неверный адрес. Для IPv6 нужен формат [host]:port.");
            }
            host = value.Substring(1, end - 1);
            portText = value.Substring(end + 2);
        }
        else
        {
            if (!value.Contains(':'))
            {
                throw new ArgumentException("Неверный адрес. Нужен формат host:port.");
            }
            var lastIndex = value.LastIndexOf(':');
            host = value.Substring(0, lastIndex);
            portText = value.Substring(lastIndex + 1);
        }

        host = host.Trim();
        if (string.IsNullOrEmpty(host))
        {
            throw new ArgumentException("В адресе отсутствует host.");
        }
        if (!int.TryParse(portText, out var port))
        {
            throw new ArgumentException("Порт должен быть числом.");
        }
        if (port < 1 || port > 65535)
        {
            throw new ArgumentException("Порт должен быть от 1 до 65535.");
        }

        return $"{host}:{port}";
    }

    public string? FindClientSettings(string gamePath)
    {
        if (!Directory.Exists(gamePath)) return null;

        foreach (var candidate in ClientSettingsCandidates)
        {
            var p = Path.Combine(gamePath, candidate);
            if (File.Exists(p)) return p;
        }

        var scriptsDir = Path.Combine(gamePath, "scripts");
        if (Directory.Exists(scriptsDir))
        {
            var found = Directory.GetFiles(scriptsDir, "RageCoop.Client.Settings.xml", SearchOption.AllDirectories)
                .Where(f => !f.Contains(".disabled-"))
                .OrderBy(f => f.Length)
                .FirstOrDefault();
            if (found != null) return found;
        }

        return Path.Combine(gamePath, ClientSettingsCandidates[1]);
    }

    public InGameMenuSettings ReadInGameMenuSettings(string gamePath)
    {
        var settings = new InGameMenuSettings();
        var settingsPath = FindClientSettings(gamePath);
        if (string.IsNullOrEmpty(settingsPath) || !File.Exists(settingsPath))
        {
            return settings;
        }

        try
        {
            var doc = XDocument.Load(settingsPath);
            var root = doc.Root;
            if (root == null) return settings;

            var menuKey = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "MenuKey", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(menuKey))
            {
                settings.MenuKey = menuKey.Trim();
            }

            var flipMenu = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "FlipMenu", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(flipMenu) && bool.TryParse(flipMenu.Trim(), out var flip))
            {
                settings.FlipMenu = flip;
            }

            var themePreset = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "ThemePreset", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(themePreset))
            {
                settings.ThemePreset = themePreset.Trim();
            }

            var accentColor = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "MenuAccentColor", StringComparison.OrdinalIgnoreCase) || string.Equals(e.Name.LocalName, "AccentColor", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(accentColor))
            {
                settings.AccentColor = accentColor.Trim();
            }

            var opacityStr = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "MenuBackgroundOpacity", StringComparison.OrdinalIgnoreCase) || string.Equals(e.Name.LocalName, "BackgroundOpacity", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(opacityStr) && double.TryParse(opacityStr.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var opacity))
            {
                settings.BackgroundOpacity = opacity;
            }

            var fontSize = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "MenuFontSize", StringComparison.OrdinalIgnoreCase) || string.Equals(e.Name.LocalName, "FontSize", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrWhiteSpace(fontSize))
            {
                settings.FontSize = fontSize.Trim();
            }
        }
        catch
        {
            // Fallback to default
        }

        return settings;
    }

    public string? UpdateInGameMenuSettings(string gamePath, InGameMenuSettings menuSettings)
    {
        var settingsPath = FindClientSettings(gamePath) ?? Path.Combine(gamePath, ClientSettingsCandidates[1]);

        var dir = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string? backupPath = null;
        if (File.Exists(settingsPath))
        {
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            backupPath = $"{settingsPath}.{stamp}.bak";
            File.Copy(settingsPath, backupPath, true);

            try
            {
                var doc = XDocument.Load(settingsPath);
                var root = doc.Root;
                if (root != null)
                {
                    ApplyMenuSettingsToXml(root, menuSettings);
                    doc.Save(settingsPath);
                    return backupPath;
                }
            }
            catch
            {
                // Re-create default if corrupted
            }
        }

        // Create fresh default XML
        var newDoc = new XDocument(
            new XElement("Settings",
                new XElement("DataDirectory", @"scripts\RageCoop\Data"),
                new XElement("DisableAlternatePause", "true"),
                new XElement("DisableTraffic", "false"),
                new XElement("FlipMenu", menuSettings.FlipMenu ? "true" : "false"),
                new XElement("LastServerAddress", "127.0.0.1:4499"),
                new XElement("LogLevel", "2"),
                new XElement("MenuKey", menuSettings.MenuKey ?? "F9"),
                new XElement("PassengerKey", "G"),
                new XElement("Password", ""),
                new XElement("Username", ""),
                new XElement("Voice", "false"),
                new XElement("WorldPedSoftLimit", "80"),
                new XElement("WorldVehicleSoftLimit", "60"),
                new XElement("ThemePreset", menuSettings.ThemePreset ?? "Default"),
                new XElement("MenuAccentColor", menuSettings.AccentColor ?? "#00FFCC"),
                new XElement("MenuBackgroundOpacity", menuSettings.BackgroundOpacity.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new XElement("MenuFontSize", menuSettings.FontSize ?? "Medium")
            )
        );
        newDoc.Save(settingsPath);
        return backupPath;
    }

    public string? UpdateClientSettings(string gamePath, string address)
    {
        return UpdateClientSettings(gamePath, address, null);
    }

    public string? UpdateClientSettings(string gamePath, string address, InGameMenuSettings? menuSettings)
    {
        address = NormalizeAddress(address);
        var settingsPath = FindClientSettings(gamePath) ?? Path.Combine(gamePath, ClientSettingsCandidates[1]);

        var dir = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string? backupPath = null;
        if (File.Exists(settingsPath))
        {
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            backupPath = $"{settingsPath}.{stamp}.bak";
            File.Copy(settingsPath, backupPath, true);

            try
            {
                var doc = XDocument.Load(settingsPath);
                var root = doc.Root;
                if (root != null)
                {
                    SetOrAddElement(root, "LastServerAddress", address);
                    if (menuSettings != null)
                    {
                        ApplyMenuSettingsToXml(root, menuSettings);
                    }
                    doc.Save(settingsPath);
                    return backupPath;
                }
            }
            catch
            {
                // Re-create default if corrupted
            }
        }

        // Create fresh default XML
        var newDoc = new XDocument(
            new XElement("Settings",
                new XElement("DataDirectory", @"scripts\RageCoop\Data"),
                new XElement("DisableAlternatePause", "true"),
                new XElement("DisableTraffic", "false"),
                new XElement("FlipMenu", menuSettings?.FlipMenu == true ? "true" : "false"),
                new XElement("LastServerAddress", address),
                new XElement("LogLevel", "2"),
                new XElement("MenuKey", menuSettings?.MenuKey ?? "F9"),
                new XElement("PassengerKey", "G"),
                new XElement("Password", ""),
                new XElement("Username", ""),
                new XElement("Voice", "false"),
                new XElement("WorldPedSoftLimit", "80"),
                new XElement("WorldVehicleSoftLimit", "60"),
                new XElement("ThemePreset", menuSettings?.ThemePreset ?? "Default"),
                new XElement("MenuAccentColor", menuSettings?.AccentColor ?? "#00FFCC"),
                new XElement("MenuBackgroundOpacity", (menuSettings?.BackgroundOpacity ?? 0.85).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new XElement("MenuFontSize", menuSettings?.FontSize ?? "Medium")
            )
        );
        newDoc.Save(settingsPath);
        return backupPath;
    }

    private static void SetOrAddElement(XElement root, string elementName, string value)
    {
        var target = root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, elementName, StringComparison.OrdinalIgnoreCase));
        if (target == null)
        {
            target = new XElement(elementName);
            root.Add(target);
        }
        target.Value = value;
    }

    private static void ApplyMenuSettingsToXml(XElement root, InGameMenuSettings menuSettings)
    {
        SetOrAddElement(root, "MenuKey", menuSettings.MenuKey ?? "F9");
        SetOrAddElement(root, "FlipMenu", menuSettings.FlipMenu ? "true" : "false");
        SetOrAddElement(root, "ThemePreset", menuSettings.ThemePreset ?? "Default");
        SetOrAddElement(root, "MenuAccentColor", menuSettings.AccentColor ?? "#00FFCC");
        SetOrAddElement(root, "MenuBackgroundOpacity", menuSettings.BackgroundOpacity.ToString(System.Globalization.CultureInfo.InvariantCulture));
        SetOrAddElement(root, "MenuFontSize", menuSettings.FontSize ?? "Medium");
    }


    public int ReadServerPort(string serverSettingsPath, int defaultPort = 4499)
    {
        if (!File.Exists(serverSettingsPath)) return defaultPort;

        try
        {
            var doc = XDocument.Load(serverSettingsPath);
            var portElem = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Port");
            if (portElem != null && int.TryParse(portElem.Value.Trim(), out var port) && port >= 1 && port <= 65535)
            {
                return port;
            }
        }
        catch
        {
            // Ignore parse errors
        }

        return defaultPort;
    }

    public void ExtractZip(string zipPath, string destination)
    {
        if (!File.Exists(zipPath)) return;
        Directory.CreateDirectory(destination);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue; // skip directories

            var destPath = Path.Combine(destination, entry.FullName);
            var destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            entry.ExtractToFile(destPath, overwrite: true);
        }
    }

    public string? GetEmbeddedModsDirectory()
    {
        var candidates = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "EmbeddedMods"),
            Path.Combine(AppContext.BaseDirectory, "Assets", "EmbeddedMods"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "EmbeddedMods"),
            @"F:\Projects\GTA5RageCoopLauncher\Assets\EmbeddedMods"
        };

        foreach (var c in candidates)
        {
            if (Directory.Exists(c) && Directory.GetFiles(c, "*.zip").Length > 0)
            {
                return c;
            }
        }

        return candidates.FirstOrDefault(Directory.Exists);
    }

    public List<string> InstallModLoadersFromAdjacentZips(string gamePath, string searchDir)
    {
        var messages = new List<string>();
        if (!Directory.Exists(gamePath)) return messages;

        var embedded = GetEmbeddedModsDirectory();
        var roots = new[] { searchDir, AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory(), embedded }
            .Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Select(d => d!).Distinct().ToArray();

        // 1. Script Hook V
        var shvMissing = ScriptHookVRequiredFiles.Any(f => !File.Exists(Path.Combine(gamePath, f)));
        if (shvMissing)
        {
            var shvZip = FindFirstMatchingZip(roots, "ScriptHookV*.zip");
            if (shvZip != null)
            {
                ExtractSpecificFilesFromZip(shvZip, gamePath, ScriptHookVRequiredFiles);
                messages.Add($"Script Hook V успешно установлен из {Path.GetFileName(shvZip)}.");
            }
        }

        // 2. ScriptHookVDotNet
        var shvdnMissing = ScriptHookVDotNetRequiredFiles.Any(f => !File.Exists(Path.Combine(gamePath, f)));
        if (shvdnMissing)
        {
            var shvdnZip = FindFirstMatchingZip(roots, "ScriptHookVDotNet*.zip");
            if (shvdnZip != null)
            {
                ExtractSpecificFilesFromZip(shvdnZip, gamePath, ScriptHookVDotNetRequiredFiles);
                messages.Add($"ScriptHookVDotNet успешно установлен из {Path.GetFileName(shvdnZip)}.");
            }
        }

        return messages;
    }

    public List<string> InstallRageCoopFromAdjacentZips(string gamePath, string appRoot, string searchDir)
    {
        var messages = new List<string>();
        var embedded = GetEmbeddedModsDirectory();
        var roots = new[] { searchDir, appRoot, Directory.GetCurrentDirectory(), embedded }
            .Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Select(d => d!).Distinct().ToArray();

        // Client
        if (!IsRageCoopClientInstalled(gamePath))
        {
            var clientZip = FindFirstMatchingZip(roots, "*RageCoop*.Client*.zip") ??
                            FindFirstMatchingZip(roots, "RageCoop.Client.zip");
            if (clientZip != null)
            {
                var scriptsDir = Path.Combine(gamePath, "scripts");
                ExtractZip(clientZip, scriptsDir);
                messages.Add($"RageCoop Client распакован из {Path.GetFileName(clientZip)} в scripts.");
            }
        }

        // Server
        if (!IsRageCoopServerInstalled(appRoot))
        {
            var serverZip = FindFirstMatchingZip(roots, "*RageCoop*.Server*.zip") ??
                            FindFirstMatchingZip(roots, "RageCoop.Server-win-x64.zip");
            if (serverZip != null)
            {
                var serverDir = Path.Combine(appRoot, "server");
                ExtractZip(serverZip, serverDir);
                messages.Add($"RageCoop Server распакован из {Path.GetFileName(serverZip)} в server.");
            }
        }

        return messages;
    }

    public List<string> InstallAllEmbeddedMods(string gamePath)
    {
        var messages = new List<string>();
        if (!Directory.Exists(gamePath))
        {
            messages.Add("Ошибка: папка GTA V не найдена.");
            return messages;
        }

        var embeddedDir = GetEmbeddedModsDirectory();
        if (string.IsNullOrEmpty(embeddedDir) || !Directory.Exists(embeddedDir))
        {
            messages.Add("Ошибка: папка со встроенными модами (Assets/EmbeddedMods) не найдена.");
            return messages;
        }

        var appRoot = AppDomain.CurrentDomain.BaseDirectory;

        // 1. Script Hook V
        var shvZip = FindFirstMatchingZip(new[] { embeddedDir }, "ScriptHookV*.zip");
        if (shvZip != null)
        {
            ExtractSpecificFilesFromZip(shvZip, gamePath, ScriptHookVRequiredFiles);
            messages.Add($"Script Hook V установлен из встроенного архива {Path.GetFileName(shvZip)}.");
        }
        else
        {
            messages.Add("Внимание: ScriptHookV.zip не найден во встроенных модах.");
        }

        // 2. ScriptHookVDotNet Enhanced
        var shvdnZip = FindFirstMatchingZip(new[] { embeddedDir }, "ScriptHookVDotNet*.zip");
        if (shvdnZip != null)
        {
            ExtractSpecificFilesFromZip(shvdnZip, gamePath, ScriptHookVDotNetRequiredFiles);
            messages.Add($"ScriptHookVDotNet Enhanced установлен из встроенного архива {Path.GetFileName(shvdnZip)}.");
        }
        else
        {
            messages.Add("Внимание: ScriptHookVDotNet.zip не найден во встроенных модах.");
        }

        // 3. RageCoop Client
        var clientZip = FindFirstMatchingZip(new[] { embeddedDir }, "*RageCoop*.Client*.zip") ??
                        FindFirstMatchingZip(new[] { embeddedDir }, "RageCoop.Client.zip");
        if (clientZip != null)
        {
            var scriptsDir = Path.Combine(gamePath, "scripts");
            Directory.CreateDirectory(scriptsDir);
            ExtractZip(clientZip, scriptsDir);
            messages.Add($"RageCoop Client установлен из встроенного архива {Path.GetFileName(clientZip)} в папку scripts.");
        }
        else
        {
            messages.Add("Внимание: RageCoop.Client.zip не найден во встроенных модах.");
        }

        // 4. RageCoop Server
        var serverZip = FindFirstMatchingZip(new[] { embeddedDir }, "*RageCoop*.Server*.zip") ??
                        FindFirstMatchingZip(new[] { embeddedDir }, "RageCoop.Server-win-x64.zip");
        if (serverZip != null)
        {
            var serverDir = Path.Combine(appRoot, "server");
            Directory.CreateDirectory(serverDir);
            ExtractZip(serverZip, serverDir);

            try
            {
                var gameServerDir = Path.Combine(gamePath, "server");
                Directory.CreateDirectory(gameServerDir);
                ExtractZip(serverZip, gameServerDir);
            }
            catch { }

            messages.Add($"RageCoop Server установлен из встроенного архива {Path.GetFileName(serverZip)}.");
        }
        else
        {
            messages.Add("Внимание: RageCoop.Server.zip не найден во встроенных модах.");
        }

        // 5. Ensure client settings exist with defaults
        try
        {
            var settings = FindClientSettings(gamePath);
            if (settings == null || !File.Exists(settings))
            {
                UpdateClientSettings(gamePath, "127.0.0.1:4499");
                messages.Add("Созданы начальные настройки RageCoop.Client.Settings.xml.");
            }
        }
        catch { }

        return messages;
    }

    public List<string> ResetToFactoryDefaults(string gamePath)
    {
        var messages = new List<string>();
        if (!Directory.Exists(gamePath))
        {
            messages.Add("Ошибка: папка GTA V не найдена.");
            return messages;
        }

        // 1. Clean previous RageCoop scripts folder if existing
        var rageCoopDir = Path.Combine(gamePath, "scripts", "RageCoop");
        try
        {
            if (Directory.Exists(rageCoopDir))
            {
                Directory.Delete(rageCoopDir, true);
                messages.Add("Очищена предыдущая конфигурация scripts/RageCoop.");
            }
        }
        catch (Exception ex)
        {
            messages.Add($"Предупреждение при очистке scripts/RageCoop: {ex.Message}");
        }

        // 2. Install all clean embedded mods
        var installMsgs = InstallAllEmbeddedMods(gamePath);
        messages.AddRange(installMsgs);

        // 3. Reset settings to clean default XML
        try
        {
            var settingsDir = Path.Combine(gamePath, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(settingsDir);
            var settingsPath = Path.Combine(settingsDir, "RageCoop.Client.Settings.xml");

            var freshDoc = new XDocument(
                new XElement("Settings",
                    new XElement("DataDirectory", @"scripts\RageCoop\Data"),
                    new XElement("DisableAlternatePause", "true"),
                    new XElement("DisableTraffic", "false"),
                    new XElement("FlipMenu", "false"),
                    new XElement("LastServerAddress", "127.0.0.1:4499"),
                    new XElement("LogLevel", "2"),
                    new XElement("MenuKey", "F9"),
                    new XElement("PassengerKey", "G"),
                    new XElement("Password", ""),
                    new XElement("Username", ""),
                    new XElement("Voice", "false"),
                    new XElement("WorldPedSoftLimit", "80"),
                    new XElement("WorldVehicleSoftLimit", "60"),
                    new XElement("ThemePreset", "Default"),
                    new XElement("MenuAccentColor", "#00FFCC"),
                    new XElement("MenuBackgroundOpacity", "0.85"),
                    new XElement("MenuFontSize", "Medium")
                )
            );
            freshDoc.Save(settingsPath);
            messages.Add("Настройки клиента сброшены к чистым заводским значениям.");
        }
        catch (Exception ex)
        {
            messages.Add($"Ошибка сброса настроек: {ex.Message}");
        }

        messages.Add("Сброс к заводским настройкам успешно завершён!");
        return messages;
    }

    public List<string> UnloadAllModsFromGame(string gamePath, bool createBackup = true)
    {
        var messages = new List<string>();
        if (string.IsNullOrWhiteSpace(gamePath) || !Directory.Exists(gamePath))
        {
            messages.Add("Ошибка: Папка игры не найдена.");
            return messages;
        }

        var modFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "dinput8.dll",
            "ScriptHookV.dll",
            "ScriptHookVDotNet.asi",
            "ScriptHookVDotNet.ini",
            "ScriptHookVDotNet2.dll",
            "ScriptHookVDotNet3.dll",
            "ScriptHookVDotNet.dll",
            "MinHook.x64.dll",
            "NativeTrainer.asi",
            "args.txt",
            "ScriptHookV.log",
            "asiloader.log",
            "ScriptHookVDotNet.log",
            "RageCoop.log",
            "xinput1_4.dll"
        };

        try
        {
            foreach (var asi in Directory.GetFiles(gamePath, "*.asi", SearchOption.TopDirectoryOnly))
            {
                modFileNames.Add(Path.GetFileName(asi));
            }
        }
        catch { }

        var modDirectoryNames = new[] { "scripts", "RageCoop" };

        string? backupDir = null;
        if (createBackup)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            backupDir = Path.Combine(gamePath, $"_mods_backup_{timestamp}");
        }

        int removedFilesCount = 0;
        int removedDirsCount = 0;

        foreach (var fileName in modFileNames)
        {
            var filePath = Path.Combine(gamePath, fileName);
            if (File.Exists(filePath))
            {
                try
                {
                    if (createBackup && !string.IsNullOrEmpty(backupDir))
                    {
                        Directory.CreateDirectory(backupDir);
                        var targetBackup = Path.Combine(backupDir, fileName);
                        File.Copy(filePath, targetBackup, true);
                    }
                    File.Delete(filePath);
                    removedFilesCount++;
                    messages.Add($"Выгружен файл: {fileName}");
                }
                catch (Exception ex)
                {
                    messages.Add($"Ошибка при выгрузке файла {fileName}: {ex.Message}");
                }
            }
        }

        foreach (var dirName in modDirectoryNames)
        {
            var dirPath = Path.Combine(gamePath, dirName);
            if (Directory.Exists(dirPath))
            {
                try
                {
                    if (createBackup && !string.IsNullOrEmpty(backupDir))
                    {
                        var targetBackupDir = Path.Combine(backupDir, dirName);
                        CopyDirectoryRecursive(dirPath, targetBackupDir);
                    }
                    Directory.Delete(dirPath, true);
                    removedDirsCount++;
                    messages.Add($"Выгружена папка: {dirName}/");
                }
                catch (Exception ex)
                {
                    messages.Add($"Ошибка при выгрузке папки {dirName}: {ex.Message}");
                }
            }
        }

        if (removedFilesCount == 0 && removedDirsCount == 0)
        {
            messages.Add("В папке игры не обнаружено установленных модов или плагинов. Игра уже чистая.");
        }
        else
        {
            if (createBackup && !string.IsNullOrEmpty(backupDir) && Directory.Exists(backupDir))
            {
                messages.Add($"Резервная копия выгруженных модов сохранена в папке: {Path.GetFileName(backupDir)}");
            }
            messages.Add($"Успешно выгружено: {removedFilesCount} файлов и {removedDirsCount} папок с модами. GTA V очищена!");
        }

        return messages;
    }

    private static void CopyDirectoryRecursive(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), true);
        }
        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            CopyDirectoryRecursive(subDir, Path.Combine(targetDir, Path.GetFileName(subDir)));
        }
    }

    public async System.Threading.Tasks.Task<List<ModUpdateInfo>> CheckOnlineUpdatesAsync()
    {
        var results = new List<ModUpdateInfo>();
        using var client = new System.Net.Http.HttpClient();
        client.Timeout = TimeSpan.FromSeconds(6);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GTA5RageCoopLauncher/1.2");

        // 1. ScriptHookVDotNet Enhanced
        var shvdn = new ModUpdateInfo
        {
            ModName = "ScriptHookVDotNet Enhanced",
            CurrentVersion = "1.1.0.5",
            LatestVersion = "1.1.0.5",
            ReleaseUrl = "https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases"
        };
        try
        {
            var json = await client.GetStringAsync("https://api.github.com/repos/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases/latest");
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("tag_name", out var tagElem))
            {
                var tag = tagElem.GetString()?.TrimStart('v', 'V') ?? "1.1.0.5";
                shvdn.LatestVersion = tag;
                shvdn.HasUpdate = string.Compare(tag, shvdn.CurrentVersion, StringComparison.OrdinalIgnoreCase) > 0;
            }
            if (root.TryGetProperty("html_url", out var urlElem))
            {
                shvdn.ReleaseUrl = urlElem.GetString() ?? shvdn.ReleaseUrl;
            }
            if (root.TryGetProperty("body", out var bodyElem))
            {
                shvdn.ReleaseNotes = bodyElem.GetString() ?? "";
            }
        }
        catch
        {
            shvdn.ReleaseNotes = "Автономный режим: используется встроенная стабильная версия.";
        }
        results.Add(shvdn);

        // 2. RageCoop (Client & Server)
        var coop = new ModUpdateInfo
        {
            ModName = "RageCoop (Client & Server)",
            CurrentVersion = "1.5.4.7",
            LatestVersion = "1.5.4.7",
            ReleaseUrl = "https://github.com/RAGECOOP/RAGECOOP-V/releases"
        };
        try
        {
            var json = await client.GetStringAsync("https://api.github.com/repos/RAGECOOP/RAGECOOP-V/releases/latest");
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("tag_name", out var tagElem))
            {
                var tag = tagElem.GetString()?.TrimStart('v', 'V') ?? "1.5.4.7";
                coop.LatestVersion = tag;
                coop.HasUpdate = string.Compare(tag, coop.CurrentVersion, StringComparison.OrdinalIgnoreCase) > 0;
            }
            if (root.TryGetProperty("html_url", out var urlElem))
            {
                coop.ReleaseUrl = urlElem.GetString() ?? coop.ReleaseUrl;
            }
            if (root.TryGetProperty("body", out var bodyElem))
            {
                coop.ReleaseNotes = bodyElem.GetString() ?? "";
            }
        }
        catch
        {
            coop.ReleaseNotes = "Автономный режим: используется встроенная стабильная версия.";
        }
        results.Add(coop);

        // 3. Script Hook V
        results.Add(new ModUpdateInfo
        {
            ModName = "Script Hook V (Alexander Blade)",
            CurrentVersion = "3889.0",
            LatestVersion = "3889.0 (Стабильная)",
            HasUpdate = false,
            ReleaseUrl = "http://www.dev-c.com/gtav/scripthookv/",
            ReleaseNotes = "Последняя поддерживаемая версия для GTA V."
        });

        return results;
    }

    private string? FindFirstMatchingZip(IEnumerable<string> dirs, string pattern)
    {
        foreach (var dir in dirs)
        {
            try
            {
                var matches = Directory.GetFiles(dir, pattern);
                if (matches.Length > 0) return matches[0];
            }
            catch { }
        }
        return null;
    }

    private void ExtractSpecificFilesFromZip(string zipPath, string destinationDir, IEnumerable<string> targetFileNames)
    {
        var targetSet = new HashSet<string>(targetFileNames, StringComparer.OrdinalIgnoreCase);
        using var archive = ZipFile.OpenRead(zipPath);

        foreach (var entry in archive.Entries)
        {
            var fileName = Path.GetFileName(entry.FullName);
            if (targetSet.Contains(fileName))
            {
                var targetPath = Path.Combine(destinationDir, fileName);
                entry.ExtractToFile(targetPath, overwrite: true);
            }
        }
    }
}
