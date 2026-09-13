using System;
using System.IO;
using System.Xml.Linq;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

public class ModServiceTests
{
    private readonly ModService _modService = new();

    [Theory]
    [InlineData("tcp://0.tcp.ngrok.io:12345", "0.tcp.ngrok.io:12345")]
    [InlineData(" udp://name.playit.gg:4499 ", "name.playit.gg:4499")]
    [InlineData("friend-host.example:62000", "friend-host.example:62000")]
    [InlineData("able-straw.auto.playit.gg:51795", "able-straw.auto.playit.gg:51795")]
    public void NormalizeAddress_ValidInputs_ReturnsNormalized(string input, string expected)
    {
        var result = _modService.NormalizeAddress(input);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("name.playit.gg:notaport")]
    [InlineData("name.playit.gg:70000")]
    [InlineData("name.playit.gg:-1")]
    [InlineData("name.playit.gg")]
    public void NormalizeAddress_InvalidInputs_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => _modService.NormalizeAddress(input));
    }

    [Fact]
    public void ReadServerPort_ParsesPortCorrectly()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var xmlFile = Path.Combine(tmp, "Settings.xml");
            File.WriteAllText(xmlFile, "<Settings><Port>4501</Port></Settings>");

            var port = _modService.ReadServerPort(xmlFile, 4499);
            Assert.Equal(4501, port);

            var fallback = _modService.ReadServerPort(Path.Combine(tmp, "NonExistent.xml"), 4499);
            Assert.Equal(4499, fallback);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateClientSettings_CreatesAndUpdatesXml()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var scriptsDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(scriptsDir);
            var settingsPath = Path.Combine(scriptsDir, "RageCoop.Client.Settings.xml");

            // 1. Initial write
            var backup1 = _modService.UpdateClientSettings(tmp, "name.playit.gg:12345");
            Assert.True(File.Exists(settingsPath));
            var text1 = File.ReadAllText(settingsPath);
            Assert.Contains("<LastServerAddress>name.playit.gg:12345</LastServerAddress>", text1);

            // 2. Second update should create backup
            var backup2 = _modService.UpdateClientSettings(tmp, "other.playit.gg:23456");
            Assert.NotNull(backup2);
            Assert.True(File.Exists(backup2));
            var text2 = File.ReadAllText(settingsPath);
            Assert.Contains("<LastServerAddress>other.playit.gg:23456</LastServerAddress>", text2);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateClientSettings_PreservesOtherNodes()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var scriptsDir = Path.Combine(tmp, "scripts", "Data");
            Directory.CreateDirectory(scriptsDir);
            var settingsPath = Path.Combine(scriptsDir, "RageCoop.Client.Settings.xml");
            File.WriteAllText(settingsPath, "<Settings><Username>Misha</Username><LastServerAddress>old:1</LastServerAddress></Settings>");

            _modService.UpdateClientSettings(tmp, "new.playit.gg:4499");
            var text = File.ReadAllText(settingsPath);

            Assert.Contains("<Username>Misha</Username>", text);
            Assert.Contains("<LastServerAddress>new.playit.gg:4499</LastServerAddress>", text);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void CheckModComponents_ValidatesFiles()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            // Empty folder -> all not installed
            var components1 = _modService.CheckModComponents(tmp);
            Assert.All(components1, c => Assert.False(c.IsInstalled));

            // Create ScriptHookV files
            foreach (var f in ModService.ScriptHookVRequiredFiles)
            {
                File.WriteAllText(Path.Combine(tmp, f), "");
            }

            var components2 = _modService.CheckModComponents(tmp);
            var shv = components2.Find(c => c.Name == "Script Hook V");
            Assert.NotNull(shv);
            Assert.True(shv.IsInstalled);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void GetSupportedVpns_ReturnsStandardVpns()
    {
        var networkService = new NetworkService();
        var vpns = networkService.GetSupportedVpns();
        Assert.NotNull(vpns);
        Assert.True(vpns.Count >= 4);
        Assert.Contains(vpns, v => v.Id == "radmin");
        Assert.Contains(vpns, v => v.Id == "wireguard");
        Assert.Contains(vpns, v => v.Id == "zerotier");
        Assert.Contains(vpns, v => v.Id == "tailscale");
    }

    [Fact]
    public void ReadInGameMenuSettings_NoXmlExists_ReturnsDefaults()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var settings = _modService.ReadInGameMenuSettings(tmp);
            Assert.NotNull(settings);
            Assert.Equal("F9", settings.MenuKey);
            Assert.False(settings.FlipMenu);
            Assert.Equal("Default", settings.ThemePreset);
            Assert.Equal("#00FFCC", settings.AccentColor);
            Assert.Equal(0.85, settings.BackgroundOpacity);
            Assert.Equal("Medium", settings.FontSize);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void ReadInGameMenuSettings_ExistingXml_ReadsAllElementsCorrectly()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            var doc = new XDocument(
                new XElement("Settings",
                    new XElement("MenuKey", "F11"),
                    new XElement("FlipMenu", "true"),
                    new XElement("ThemePreset", "Cyberpunk"),
                    new XElement("MenuAccentColor", "#FF0055"),
                    new XElement("MenuBackgroundOpacity", "0.65"),
                    new XElement("MenuFontSize", "Large"),
                    new XElement("Username", "TestUser")
                )
            );
            doc.Save(settingsPath);

            var settings = _modService.ReadInGameMenuSettings(tmp);
            Assert.NotNull(settings);
            Assert.Equal("F11", settings.MenuKey);
            Assert.True(settings.FlipMenu);
            Assert.Equal("Cyberpunk", settings.ThemePreset);
            Assert.Equal("#FF0055", settings.AccentColor);
            Assert.Equal(0.65, settings.BackgroundOpacity);
            Assert.Equal("Large", settings.FontSize);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateInGameMenuSettings_UpdatesElementsAndCreatesBackup()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            var initialDoc = new XDocument(
                new XElement("Settings",
                    new XElement("MenuKey", "F9"),
                    new XElement("FlipMenu", "false"),
                    new XElement("ThemePreset", "Default"),
                    new XElement("MenuAccentColor", "#00FFCC"),
                    new XElement("MenuBackgroundOpacity", "0.85"),
                    new XElement("MenuFontSize", "Medium")
                )
            );
            initialDoc.Save(settingsPath);

            var updateSettings = new InGameMenuSettings
            {
                MenuKey = "F12",
                FlipMenu = true,
                ThemePreset = "DarkVibe",
                AccentColor = "#112233",
                BackgroundOpacity = 0.90,
                FontSize = "Small"
            };

            var backupPath = _modService.UpdateInGameMenuSettings(tmp, updateSettings);
            Assert.NotNull(backupPath);
            Assert.True(File.Exists(backupPath));

            var updatedXml = File.ReadAllText(settingsPath);
            Assert.Contains("<MenuKey>F12</MenuKey>", updatedXml);
            Assert.Contains("<FlipMenu>true</FlipMenu>", updatedXml);
            Assert.Contains("<ThemePreset>DarkVibe</ThemePreset>", updatedXml);
            Assert.Contains("<MenuAccentColor>#112233</MenuAccentColor>", updatedXml);
            Assert.Contains("<MenuBackgroundOpacity>0.9</MenuBackgroundOpacity>", updatedXml);
            Assert.Contains("<MenuFontSize>Small</MenuFontSize>", updatedXml);

            var backupXml = File.ReadAllText(backupPath);
            Assert.Contains("<MenuKey>F9</MenuKey>", backupXml);
            Assert.Contains("<FlipMenu>false</FlipMenu>", backupXml);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateInGameMenuSettings_PreservesOtherNodes()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            var initialDoc = new XDocument(
                new XElement("Settings",
                    new XElement("Username", "SecretAgent"),
                    new XElement("Password", "TopSecretPass"),
                    new XElement("LastServerAddress", "playit.gg:12345"),
                    new XElement("MenuKey", "F9")
                )
            );
            initialDoc.Save(settingsPath);

            var updateSettings = new InGameMenuSettings
            {
                MenuKey = "F11",
                FlipMenu = true,
                ThemePreset = "Neon",
                AccentColor = "#FF8800",
                BackgroundOpacity = 0.70,
                FontSize = "Large"
            };

            _modService.UpdateInGameMenuSettings(tmp, updateSettings);

            var updatedXml = File.ReadAllText(settingsPath);
            Assert.Contains("<Username>SecretAgent</Username>", updatedXml);
            Assert.Contains("<Password>TopSecretPass</Password>", updatedXml);
            Assert.Contains("<LastServerAddress>playit.gg:12345</LastServerAddress>", updatedXml);
            Assert.Contains("<MenuKey>F11</MenuKey>", updatedXml);
            Assert.Contains("<FlipMenu>true</FlipMenu>", updatedXml);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateClientSettings_WithInGameMenuSettings_UpdatesBothAddressAndMenuSettings()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            var initialDoc = new XDocument(
                new XElement("Settings",
                    new XElement("Username", "MultiTestUser"),
                    new XElement("LastServerAddress", "old.example:1111"),
                    new XElement("MenuKey", "F9"),
                    new XElement("FlipMenu", "false")
                )
            );
            initialDoc.Save(settingsPath);

            var menuSettings = new InGameMenuSettings
            {
                MenuKey = "F12",
                FlipMenu = true,
                ThemePreset = "Sunset",
                AccentColor = "#FF5533",
                BackgroundOpacity = 0.80,
                FontSize = "Large"
            };

            var backupPath = _modService.UpdateClientSettings(tmp, "new.example:2222", menuSettings);
            Assert.NotNull(backupPath);
            Assert.True(File.Exists(backupPath));

            var updatedXml = File.ReadAllText(settingsPath);
            Assert.Contains("<Username>MultiTestUser</Username>", updatedXml);
            Assert.Contains("<LastServerAddress>new.example:2222</LastServerAddress>", updatedXml);
            Assert.Contains("<MenuKey>F12</MenuKey>", updatedXml);
            Assert.Contains("<FlipMenu>true</FlipMenu>", updatedXml);
            Assert.Contains("<ThemePreset>Sunset</ThemePreset>", updatedXml);
            Assert.Contains("<MenuAccentColor>#FF5533</MenuAccentColor>", updatedXml);
            Assert.Contains("<MenuBackgroundOpacity>0.8</MenuBackgroundOpacity>", updatedXml);
            Assert.Contains("<MenuFontSize>Large</MenuFontSize>", updatedXml);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UpdateInGameMenuSettings_FlipMenuToggle_TogglesCorrectly()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);

            // Initial: FlipMenu = false
            var settings = new InGameMenuSettings { FlipMenu = false };
            _modService.UpdateInGameMenuSettings(tmp, settings);
            var read1 = _modService.ReadInGameMenuSettings(tmp);
            Assert.False(read1.FlipMenu);

            // Toggle to true
            settings.FlipMenu = true;
            _modService.UpdateInGameMenuSettings(tmp, settings);
            var read2 = _modService.ReadInGameMenuSettings(tmp);
            Assert.True(read2.FlipMenu);

            // Toggle back to false
            settings.FlipMenu = false;
            _modService.UpdateInGameMenuSettings(tmp, settings);
            var read3 = _modService.ReadInGameMenuSettings(tmp);
            Assert.False(read3.FlipMenu);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Theory]
    [InlineData("F9")]
    [InlineData("F11")]
    [InlineData("F12")]
    public void UpdateInGameMenuSettings_MenuKeyOptions_SetsKeyCorrectly(string key)
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            var settings = new InGameMenuSettings { MenuKey = key };
            _modService.UpdateInGameMenuSettings(tmp, settings);

            var read = _modService.ReadInGameMenuSettings(tmp);
            Assert.Equal(key, read.MenuKey);

            var settingsPath = _modService.FindClientSettings(tmp);
            Assert.NotNull(settingsPath);
            var xml = File.ReadAllText(settingsPath);
            Assert.Contains($"<MenuKey>{key}</MenuKey>", xml);
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UnloadAllModsFromGame_RemovesAllModFilesAndCreatesBackup()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            // Create mock game files
            File.WriteAllText(Path.Combine(tmp, "GTA5.exe"), "fake_binary");
            File.WriteAllText(Path.Combine(tmp, "dinput8.dll"), "fake_loader");
            File.WriteAllText(Path.Combine(tmp, "ScriptHookV.dll"), "fake_shv");
            File.WriteAllText(Path.Combine(tmp, "ScriptHookVDotNet.asi"), "fake_asi");
            File.WriteAllText(Path.Combine(tmp, "custom_mod.asi"), "custom_asi");
            File.WriteAllText(Path.Combine(tmp, "args.txt"), "fake_args");

            var scriptsDir = Path.Combine(tmp, "scripts");
            Directory.CreateDirectory(scriptsDir);
            File.WriteAllText(Path.Combine(scriptsDir, "RageCoop.Client.dll"), "fake_coop");

            var msgs = _modService.UnloadAllModsFromGame(tmp, createBackup: true);

            // GTA5.exe must remain intact
            Assert.True(File.Exists(Path.Combine(tmp, "GTA5.exe")));

            // Mod files must be gone
            Assert.False(File.Exists(Path.Combine(tmp, "dinput8.dll")));
            Assert.False(File.Exists(Path.Combine(tmp, "ScriptHookV.dll")));
            Assert.False(File.Exists(Path.Combine(tmp, "ScriptHookVDotNet.asi")));
            Assert.False(File.Exists(Path.Combine(tmp, "custom_mod.asi")));
            Assert.False(File.Exists(Path.Combine(tmp, "args.txt")));
            Assert.False(Directory.Exists(scriptsDir));

            // Backup directory must exist and contain backed up files
            var backupDirs = Directory.GetDirectories(tmp, "_mods_backup_*");
            Assert.Single(backupDirs);
            Assert.True(File.Exists(Path.Combine(backupDirs[0], "dinput8.dll")));
            Assert.True(File.Exists(Path.Combine(backupDirs[0], "ScriptHookV.dll")));
            Assert.True(File.Exists(Path.Combine(backupDirs[0], "scripts", "RageCoop.Client.dll")));

            Assert.Contains(msgs, m => m.Contains("GTA V очищена"));
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void UnloadAllModsFromGame_WhenAlreadyClean_ReportsClean()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmp);
        try
        {
            File.WriteAllText(Path.Combine(tmp, "GTA5.exe"), "clean_game");

            var msgs = _modService.UnloadAllModsFromGame(tmp, createBackup: true);

            Assert.True(File.Exists(Path.Combine(tmp, "GTA5.exe")));
            Assert.Contains(msgs, m => m.Contains("Игра уже чистая"));
        }
        finally
        {
            Directory.Delete(tmp, true);
        }
    }
}
