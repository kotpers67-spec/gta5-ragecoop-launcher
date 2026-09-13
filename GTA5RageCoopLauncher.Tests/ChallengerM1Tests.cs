using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

public class ChallengerM1Tests
{
    private readonly ModService _modService = new();

    [Fact]
    public void BackwardCompatibility_ExistingCallers_PreserveAllStateAndNoThrow()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_challenger_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            // Initial state with customized user settings
            var initialDoc = new XDocument(
                new XElement("Settings",
                    new XElement("Username", "VeteranPlayer"),
                    new XElement("Password", "P@ssw0rd!#$"),
                    new XElement("MasterServer", "https://master.ragecoop.org/"),
                    new XElement("LogLevel", "3"),
                    new XElement("LastServerAddress", "initial.host.com:4499"),
                    new XElement("FlipMenu", "true"),
                    new XElement("MenuKey", "F12")
                )
            );
            initialDoc.Save(settingsPath);

            // Caller 1: PlayerViewModel.cs:134 invokes _modService.UpdateClientSettings(GamePath, normalized)
            var backup1 = _modService.UpdateClientSettings(tmp, "player.playit.gg:12345");
            Assert.NotNull(backup1);
            Assert.True(File.Exists(backup1));

            var doc1 = XDocument.Load(settingsPath);
            Assert.Equal("player.playit.gg:12345", doc1.Root?.Element("LastServerAddress")?.Value);
            Assert.Equal("VeteranPlayer", doc1.Root?.Element("Username")?.Value);
            Assert.Equal("P@ssw0rd!#$", doc1.Root?.Element("Password")?.Value);
            Assert.Equal("https://master.ragecoop.org/", doc1.Root?.Element("MasterServer")?.Value);
            Assert.Equal("3", doc1.Root?.Element("LogLevel")?.Value);
            Assert.Equal("true", doc1.Root?.Element("FlipMenu")?.Value);
            Assert.Equal("F12", doc1.Root?.Element("MenuKey")?.Value);

            // Caller 2: FriendConnectDialog.xaml.cs:104 invokes _modService.UpdateClientSettings(gamePath, _info.FullAddress)
            var backup2 = _modService.UpdateClientSettings(tmp, "friend.playit.gg:54321");
            Assert.NotNull(backup2);
            Assert.True(File.Exists(backup2));

            var doc2 = XDocument.Load(settingsPath);
            Assert.Equal("friend.playit.gg:54321", doc2.Root?.Element("LastServerAddress")?.Value);
            Assert.Equal("VeteranPlayer", doc2.Root?.Element("Username")?.Value);
            Assert.Equal("P@ssw0rd!#$", doc2.Root?.Element("Password")?.Value);

            // Caller 3: Embedded mods init - File does not exist scenario
            var tmpClean = Path.Combine(Path.GetTempPath(), "ragecoop_clean_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmpClean);
            try
            {
                var cleanBackup = _modService.UpdateClientSettings(tmpClean, "127.0.0.1:4499");
                Assert.Null(cleanBackup); // No prior file to backup

                var cleanSettings = _modService.FindClientSettings(tmpClean);
                Assert.NotNull(cleanSettings);
                Assert.True(File.Exists(cleanSettings));

                var docClean = XDocument.Load(cleanSettings);
                Assert.Equal("127.0.0.1:4499", docClean.Root?.Element("LastServerAddress")?.Value);
                Assert.Equal("F9", docClean.Root?.Element("MenuKey")?.Value);
                Assert.Equal("false", docClean.Root?.Element("FlipMenu")?.Value);
            }
            finally
            {
                if (Directory.Exists(tmpClean)) Directory.Delete(tmpClean, true);
            }
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void AdversarialXmlPreservation_PreservesAllElementsCommentsAndCData()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_adv_xml_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            var complexXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Settings>
  <!-- Vital User Settings -->
  <Username>Elite_Sniper_99</Username>
  <Password>Super#Secure@P@ss2026!</Password>
  <MasterServer>https://custom-master.community.net/api</MasterServer>
  <LogLevel>4</LogLevel>
  <DataDirectory>scripts\RageCoop\Data</DataDirectory>
  <DisableAlternatePause>false</DisableAlternatePause>
  <DisableTraffic>true</DisableTraffic>
  <PassengerKey>H</PassengerKey>
  <Voice>true</Voice>
  <WorldPedSoftLimit>120</WorldPedSoftLimit>
  <WorldVehicleSoftLimit>90</WorldVehicleSoftLimit>
  <!-- Third-party add-on configs -->
  <CustomModModule version=""2.1"">
    <PluginGuid>A1B2C3D4</PluginGuid>
  </CustomModModule>
</Settings>";
            File.WriteAllText(settingsPath, complexXml);

            var newMenuSettings = new InGameMenuSettings
            {
                MenuKey = "F11",
                FlipMenu = true,
                ThemePreset = "CyberpunkNeon",
                AccentColor = "#FF007F",
                BackgroundOpacity = 0.90,
                FontSize = "Large"
            };

            var backup = _modService.UpdateInGameMenuSettings(tmp, newMenuSettings);
            Assert.NotNull(backup);
            Assert.True(File.Exists(backup));

            var doc = XDocument.Load(settingsPath);
            var root = doc.Root;
            Assert.NotNull(root);

            // Assert menu settings applied
            Assert.Equal("F11", root.Element("MenuKey")?.Value);
            Assert.Equal("true", root.Element("FlipMenu")?.Value);
            Assert.Equal("CyberpunkNeon", root.Element("ThemePreset")?.Value);
            Assert.Equal("#FF007F", root.Element("MenuAccentColor")?.Value);
            Assert.Equal("0.9", root.Element("MenuBackgroundOpacity")?.Value);
            Assert.Equal("Large", root.Element("MenuFontSize")?.Value);

            // Assert ALL prior nodes are preserved
            Assert.Equal("Elite_Sniper_99", root.Element("Username")?.Value);
            Assert.Equal("Super#Secure@P@ss2026!", root.Element("Password")?.Value);
            Assert.Equal("https://custom-master.community.net/api", root.Element("MasterServer")?.Value);
            Assert.Equal("4", root.Element("LogLevel")?.Value);
            Assert.Equal(@"scripts\RageCoop\Data", root.Element("DataDirectory")?.Value);
            Assert.Equal("false", root.Element("DisableAlternatePause")?.Value);
            Assert.Equal("true", root.Element("DisableTraffic")?.Value);
            Assert.Equal("H", root.Element("PassengerKey")?.Value);
            Assert.Equal("true", root.Element("Voice")?.Value);
            Assert.Equal("120", root.Element("WorldPedSoftLimit")?.Value);
            Assert.Equal("90", root.Element("WorldVehicleSoftLimit")?.Value);

            // Assert custom nested structure and attributes preserved
            var customElem = root.Element("CustomModModule");
            Assert.NotNull(customElem);
            Assert.Equal("2.1", customElem.Attribute("version")?.Value);
            Assert.Equal("A1B2C3D4", customElem.Element("PluginGuid")?.Value);

            // Verify comments are preserved in XDocument
            var comments = root.Nodes().OfType<XComment>().ToList();
            Assert.Contains(comments, c => c.Value.Contains("Vital User Settings"));
            Assert.Contains(comments, c => c.Value.Contains("Third-party add-on configs"));
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void CaseInsensitiveTagReplacement_PreventsDuplicateTags()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_case_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            // Initial XML with lower-case element names
            var xmlWithLower = @"<Settings>
  <username>CaseSensitiveGuy</username>
  <menukey>F9</menukey>
  <flipmenu>false</flipmenu>
</Settings>";
            File.WriteAllText(settingsPath, xmlWithLower);

            var menuSettings = new InGameMenuSettings
            {
                MenuKey = "F12",
                FlipMenu = true
            };

            _modService.UpdateInGameMenuSettings(tmp, menuSettings);

            var doc = XDocument.Load(settingsPath);
            var root = doc.Root;
            Assert.NotNull(root);

            // Check no duplicate elements were added
            var menuKeyElements = root.Elements().Where(e => string.Equals(e.Name.LocalName, "MenuKey", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Single(menuKeyElements);
            Assert.Equal("F12", menuKeyElements[0].Value);

            var flipMenuElements = root.Elements().Where(e => string.Equals(e.Name.LocalName, "FlipMenu", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Single(flipMenuElements);
            Assert.Equal("true", flipMenuElements[0].Value);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void FlipMenuSemantics_AntiRadarOverlap_Verification()
    {
        // 1. InGameMenuSettings model default: FlipMenu must be false (left side)
        var model = new InGameMenuSettings();
        Assert.False(model.FlipMenu);

        // 2. LauncherConfig model default: InGameFlipMenu must be false
        var config = new LauncherConfig();
        Assert.False(config.InGameFlipMenu);

        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_flip_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            // Test case A: FlipMenu = false (left side, default)
            _modService.UpdateInGameMenuSettings(tmp, new InGameMenuSettings { FlipMenu = false });
            var readA = _modService.ReadInGameMenuSettings(tmp);
            Assert.False(readA.FlipMenu);
            var xmlA = File.ReadAllText(settingsPath);
            Assert.Contains("<FlipMenu>false</FlipMenu>", xmlA);

            // Test case B: FlipMenu = true (right side, anti-radar overlap)
            _modService.UpdateInGameMenuSettings(tmp, new InGameMenuSettings { FlipMenu = true });
            var readB = _modService.ReadInGameMenuSettings(tmp);
            Assert.True(readB.FlipMenu);
            var xmlB = File.ReadAllText(settingsPath);
            Assert.Contains("<FlipMenu>true</FlipMenu>", xmlB);

            // Test case C: Read variations: "True", "TRUE", "false", "FALSE"
            File.WriteAllText(settingsPath, "<Settings><FlipMenu>True</FlipMenu></Settings>");
            Assert.True(_modService.ReadInGameMenuSettings(tmp).FlipMenu);

            File.WriteAllText(settingsPath, "<Settings><FlipMenu>TRUE</FlipMenu></Settings>");
            Assert.True(_modService.ReadInGameMenuSettings(tmp).FlipMenu);

            File.WriteAllText(settingsPath, "<Settings><FlipMenu>FALSE</FlipMenu></Settings>");
            Assert.False(_modService.ReadInGameMenuSettings(tmp).FlipMenu);

            File.WriteAllText(settingsPath, "<Settings><FlipMenu>invalid_bool</FlipMenu></Settings>");
            Assert.False(_modService.ReadInGameMenuSettings(tmp).FlipMenu);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void CultureInvariant_DecimalSerialization_RussianCulture()
    {
        var prevCulture = Thread.CurrentThread.CurrentCulture;
        var prevUiCulture = Thread.CurrentThread.CurrentUICulture;

        try
        {
            // Simulate Russian Windows locale where NumberDecimalSeparator is ','
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("ru-RU");

            var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_culture_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                var settings = new InGameMenuSettings
                {
                    BackgroundOpacity = 0.85
                };

                _modService.UpdateInGameMenuSettings(tmp, settings);

                var settingsPath = _modService.FindClientSettings(tmp);
                Assert.NotNull(settingsPath);
                var xml = File.ReadAllText(settingsPath);

                // Critical: XML standard must use dot '.', never comma ','
                Assert.Contains("<MenuBackgroundOpacity>0.85</MenuBackgroundOpacity>", xml);
                Assert.DoesNotContain("<MenuBackgroundOpacity>0,85</MenuBackgroundOpacity>", xml);

                // Critical: ReadInGameMenuSettings must parse invariant float without losing precision or throwing
                var read = _modService.ReadInGameMenuSettings(tmp);
                Assert.Equal(0.85, read.BackgroundOpacity, precision: 2);
            }
            finally
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = prevCulture;
            Thread.CurrentThread.CurrentUICulture = prevUiCulture;
        }
    }

    [Fact]
    public void CorruptedXmlResilience_DoesNotCrashAndRecoversGracefully()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_corrupt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var dataDir = Path.Combine(tmp, "scripts", "RageCoop", "Data");
            Directory.CreateDirectory(dataDir);
            var settingsPath = Path.Combine(dataDir, "RageCoop.Client.Settings.xml");

            // Scenario 1: Zero-byte empty file
            File.WriteAllText(settingsPath, "");
            var readEmpty = _modService.ReadInGameMenuSettings(tmp);
            Assert.Equal("F9", readEmpty.MenuKey);
            Assert.False(readEmpty.FlipMenu);

            // Updating zero-byte file should recover and create valid XML
            _modService.UpdateInGameMenuSettings(tmp, new InGameMenuSettings { MenuKey = "F12" });
            var recoveredDoc1 = XDocument.Load(settingsPath);
            Assert.Equal("F12", recoveredDoc1.Root?.Element("MenuKey")?.Value);

            // Scenario 2: Truncated / malformed XML
            File.WriteAllText(settingsPath, "<Settings><BrokenTag>Unclosed");
            var readCorrupt = _modService.ReadInGameMenuSettings(tmp);
            Assert.Equal("F9", readCorrupt.MenuKey);

            _modService.UpdateInGameMenuSettings(tmp, new InGameMenuSettings { MenuKey = "F11" });
            var recoveredDoc2 = XDocument.Load(settingsPath);
            Assert.Equal("F11", recoveredDoc2.Root?.Element("MenuKey")?.Value);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void DirectoryCreation_DeepNonExistentDirectory_Succeeds()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_deep_" + Guid.NewGuid().ToString("N"));
        // Directory does not exist at all yet!
        try
        {
            var menuSettings = new InGameMenuSettings
            {
                MenuKey = "F12",
                FlipMenu = true,
                AccentColor = "#112233"
            };

            var backup = _modService.UpdateInGameMenuSettings(tmp, menuSettings);
            Assert.Null(backup); // No previous file to backup

            var settingsPath = _modService.FindClientSettings(tmp);
            Assert.NotNull(settingsPath);
            Assert.True(File.Exists(settingsPath));

            var read = _modService.ReadInGameMenuSettings(tmp);
            Assert.Equal("F12", read.MenuKey);
            Assert.True(read.FlipMenu);
            Assert.Equal("#112233", read.AccentColor);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }
}
