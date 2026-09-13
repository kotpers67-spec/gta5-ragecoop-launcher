using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

/// <summary>
/// Adversarial, stress, and edge-case tests for ModService XML operations and InGameMenuSettings.
/// Tested by challenger_m1_1.
/// </summary>
public class ModServiceAdversarialTests : IDisposable
{
    private readonly ModService _modService = new();
    private readonly string _tempDir;

    public ModServiceAdversarialTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "RageCoopAdvTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }
        catch
        {
            // Best effort cleanup
        }
    }

    private string CreateSettingsFile(string relativePath, string content)
    {
        var fullPath = Path.Combine(_tempDir, relativePath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    private string CreateSettingsFileBinary(string relativePath, byte[] bytes)
    {
        var fullPath = Path.Combine(_tempDir, relativePath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllBytes(fullPath, bytes);
        return fullPath;
    }

    // =========================================================================
    // SECTION 1: Corrupted XML, Missing Directories, Empty Files, Malformed Tags
    // =========================================================================

    [Fact]
    public void ReadInGameMenuSettings_MissingGameDirectory_ReturnsSafeDefaults()
    {
        var nonExistentPath = Path.Combine(_tempDir, "DoesNotExist_" + Guid.NewGuid().ToString("N"));

        var settings = _modService.ReadInGameMenuSettings(nonExistentPath);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReadInGameMenuSettings_NullOrWhitespaceDirectory_ReturnsSafeDefaults(string? path)
    {
        var settings = _modService.ReadInGameMenuSettings(path!);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Fact]
    public void ReadInGameMenuSettings_EmptyXmlFile_ReturnsSafeDefaults()
    {
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", "");

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Fact]
    public void ReadInGameMenuSettings_WhitespaceOnlyXmlFile_ReturnsSafeDefaults()
    {
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", "   \r\n\t  \n  ");

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Fact]
    public void ReadInGameMenuSettings_BinaryGarbage_ReturnsSafeDefaults()
    {
        byte[] junk = [0x00, 0xFF, 0xFE, 0xBA, 0xBE, 0xCA, 0xFE, 0x01, 0x02, 0x03];
        CreateSettingsFileBinary(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", junk);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Theory]
    [InlineData("<Settings><MenuKey>F12</MenuKey><FlipMenu>true")] // Truncated
    [InlineData("<Settings><MenuKey></Settings>")]                  // Invalid nesting
    [InlineData("<?xml version=\"1.0\" encoding=\"utf-8\"?>")]      // Header only, no root
    [InlineData("<!DOCTYPE html><html><body>Error</body></html>")]  // HTML instead of XML
    [InlineData("<Settings><MenuKey>F12</MenuKey><<>>")]             // Corrupted syntax
    [InlineData("<Settings>")]                                      // Unclosed root
    [InlineData("random non-xml text error log dump")]               // Plain text
    public void ReadInGameMenuSettings_MalformedXmlFormats_ReturnsSafeDefaults(string malformedXml)
    {
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", malformedXml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Fact]
    public void ReadInGameMenuSettings_NonSettingsRootTag_StillReadsElementsSafely()
    {
        var xml = @"<Configuration>
            <MenuKey>F11</MenuKey>
            <FlipMenu>true</FlipMenu>
            <ThemePreset>Cyberpunk</ThemePreset>
        </Configuration>";
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", xml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F11", settings.MenuKey);
        Assert.True(settings.FlipMenu);
        Assert.Equal("Cyberpunk", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    [Fact]
    public void ReadInGameMenuSettings_EmptyElementsAndBadTypes_FallBackToDefaults()
    {
        var xml = @"<Settings>
            <MenuKey>   </MenuKey>
            <FlipMenu>NotABoolean</FlipMenu>
            <ThemePreset></ThemePreset>
            <MenuAccentColor>   </MenuAccentColor>
            <MenuBackgroundOpacity>NotAFloat</MenuBackgroundOpacity>
            <MenuFontSize></MenuFontSize>
        </Settings>";
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", xml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.NotNull(settings);
        Assert.Equal("F9", settings.MenuKey);
        Assert.False(settings.FlipMenu);
        Assert.Equal("Default", settings.ThemePreset);
        Assert.Equal("#00FFCC", settings.AccentColor);
        Assert.Equal(0.85, settings.BackgroundOpacity);
        Assert.Equal("Medium", settings.FontSize);
    }

    // =========================================================================
    // SECTION 2: Extreme Values for Opacity and Invalid Keys
    // =========================================================================

    [Theory]
    [InlineData("0.0", 0.0)]
    [InlineData("0", 0.0)]
    [InlineData("1.0", 1.0)]
    [InlineData("1", 1.0)]
    [InlineData("0.5", 0.5)]
    [InlineData("999.0", 999.0)]
    [InlineData("-1.0", -1.0)]
    [InlineData("-999.5", -999.5)]
    [InlineData("0.00001", 0.00001)]
    [InlineData("1000000.0", 1000000.0)]
    public void ReadInGameMenuSettings_ExtremeOpacityNumeric_ParsesCorrectly(string opacityInput, double expected)
    {
        var xml = $@"<Settings>
            <MenuBackgroundOpacity>{opacityInput}</MenuBackgroundOpacity>
        </Settings>";
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", xml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.Equal(expected, settings.BackgroundOpacity, precision: 4);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    public void ReadInGameMenuSettings_SpecialFloatLiterals_ParsedByDotNet(string literal)
    {
        var xml = $@"<Settings>
            <MenuBackgroundOpacity>{literal}</MenuBackgroundOpacity>
        </Settings>";
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", xml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        // Documents current .NET double.TryParse behavior on float literals
        Assert.False(double.IsFinite(settings.BackgroundOpacity));
    }

    [Theory]
    [InlineData("0,85")] // Comma decimal separator not invariant
    [InlineData("0.85.0")]
    [InlineData("abc")]
    [InlineData("--1.0")]
    public void ReadInGameMenuSettings_InvalidStringOpacity_KeepsDefault(string invalidOpacity)
    {
        var xml = $@"<Settings>
            <MenuBackgroundOpacity>{invalidOpacity}</MenuBackgroundOpacity>
        </Settings>";
        CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", xml);

        var settings = _modService.ReadInGameMenuSettings(_tempDir);

        Assert.Equal(0.85, settings.BackgroundOpacity);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(999.0)]
    [InlineData(-5.0)]
    [InlineData(0.001)]
    public void UpdateInGameMenuSettings_ExtremeOpacityValues_WritesAndRoundtrips(double testOpacity)
    {
        var update = new InGameMenuSettings
        {
            MenuKey = "F9",
            BackgroundOpacity = testOpacity
        };

        _modService.UpdateInGameMenuSettings(_tempDir, update);

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal(testOpacity, readBack.BackgroundOpacity, precision: 4);

        var settingsPath = _modService.FindClientSettings(_tempDir)!;
        var xml = File.ReadAllText(settingsPath);
        Assert.Contains(testOpacity.ToString(CultureInfo.InvariantCulture), xml);
    }

    [Fact]
    public void UpdateInGameMenuSettings_NullValuesInModel_UsesSafeFallbacks()
    {
        var update = new InGameMenuSettings
        {
            MenuKey = null!,
            ThemePreset = null!,
            AccentColor = null!,
            FontSize = null!
        };

        _modService.UpdateInGameMenuSettings(_tempDir, update);

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal("F9", readBack.MenuKey);
        Assert.Equal("Default", readBack.ThemePreset);
        Assert.Equal("#00FFCC", readBack.AccentColor);
        Assert.Equal("Medium", readBack.FontSize);
    }

    [Theory]
    [InlineData("INVALID_KEY_999")]
    [InlineData("F99")]
    [InlineData("Shift+Ctrl+Alt+F12")]
    [InlineData("MouseButton4")]
    [InlineData("NumPad*")]
    public void UpdateInGameMenuSettings_UnusualKeys_PersistsSafely(string customKey)
    {
        var update = new InGameMenuSettings
        {
            MenuKey = customKey
        };

        _modService.UpdateInGameMenuSettings(_tempDir, update);

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal(customKey, readBack.MenuKey);

        var settingsPath = _modService.FindClientSettings(_tempDir)!;
        var xml = File.ReadAllText(settingsPath);
        Assert.Contains($"<MenuKey>{customKey}</MenuKey>", xml);
    }

    [Fact]
    public void UpdateInGameMenuSettings_SpecialCharactersAndXmlInjection_ProperlyEscapes()
    {
        var maliciousKey = "F9<script>alert('xss')</script>";
        var maliciousColor = "\"><evilTag attr=\"test\"/>";

        var update = new InGameMenuSettings
        {
            MenuKey = maliciousKey,
            AccentColor = maliciousColor
        };

        _modService.UpdateInGameMenuSettings(_tempDir, update);

        var settingsPath = _modService.FindClientSettings(_tempDir)!;
        var doc = XDocument.Load(settingsPath);
        Assert.NotNull(doc.Root);

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal(maliciousKey, readBack.MenuKey);
        Assert.Equal(maliciousColor, readBack.AccentColor);
    }

    [Fact]
    public void UpdateInGameMenuSettings_NullGamePath_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _modService.UpdateInGameMenuSettings(null!, new InGameMenuSettings()));
    }

    // =========================================================================
    // SECTION 3: Backup Generation (.bak) Under Rapid and Multiple Updates
    // =========================================================================

    [Fact]
    public void UpdateInGameMenuSettings_FirstUpdateWhenFileMissing_ReturnsNullBackupAndCreatesFile()
    {
        var update = new InGameMenuSettings { MenuKey = "F9" };

        var backup = _modService.UpdateInGameMenuSettings(_tempDir, update);

        Assert.Null(backup);

        var settingsPath = _modService.FindClientSettings(_tempDir);
        Assert.NotNull(settingsPath);
        Assert.True(File.Exists(settingsPath));
    }

    [Fact]
    public void UpdateInGameMenuSettings_SecondUpdate_CreatesBackupOfFirstContent()
    {
        var update1 = new InGameMenuSettings { MenuKey = "F9", ThemePreset = "OriginalTheme" };
        _modService.UpdateInGameMenuSettings(_tempDir, update1);

        var update2 = new InGameMenuSettings { MenuKey = "F12", ThemePreset = "NewTheme" };
        var backupPath = _modService.UpdateInGameMenuSettings(_tempDir, update2);

        Assert.NotNull(backupPath);
        Assert.True(File.Exists(backupPath));

        var backupContent = File.ReadAllText(backupPath);
        Assert.Contains("<ThemePreset>OriginalTheme</ThemePreset>", backupContent);
        Assert.Contains("<MenuKey>F9</MenuKey>", backupContent);

        var settingsPath = _modService.FindClientSettings(_tempDir)!;
        var currentContent = File.ReadAllText(settingsPath);
        Assert.Contains("<ThemePreset>NewTheme</ThemePreset>", currentContent);
        Assert.Contains("<MenuKey>F12</MenuKey>", currentContent);
    }

    [Fact]
    public void UpdateInGameMenuSettings_MultipleRapidUpdatesInSameSecond_DoesNotCrash()
    {
        _modService.UpdateInGameMenuSettings(_tempDir, new InGameMenuSettings { MenuKey = "F9" });

        for (int i = 0; i < 10; i++)
        {
            var update = new InGameMenuSettings
            {
                MenuKey = "F11",
                AccentColor = $"#00000{i}"
            };

            var backup = _modService.UpdateInGameMenuSettings(_tempDir, update);
            Assert.NotNull(backup);
            Assert.True(File.Exists(backup));
        }

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal("F11", readBack.MenuKey);
        Assert.Equal("#000009", readBack.AccentColor);
    }

    [Fact]
    public void UpdateInGameMenuSettings_RapidUpdatesWithinSameSecond_OverwritesPriorBakFile()
    {
        _modService.UpdateInGameMenuSettings(_tempDir, new InGameMenuSettings { MenuKey = "VERSION_0" });
        _modService.UpdateInGameMenuSettings(_tempDir, new InGameMenuSettings { MenuKey = "VERSION_1" });
        _modService.UpdateInGameMenuSettings(_tempDir, new InGameMenuSettings { MenuKey = "VERSION_2" });

        var bakFiles = Directory.GetFiles(_tempDir, "*.bak", SearchOption.AllDirectories);
        Assert.Single(bakFiles);

        var bakContent = File.ReadAllText(bakFiles[0]);
        // Documents that second-level timestamp means VERSION_0 is overwritten by VERSION_1
        Assert.False(bakContent.Contains("VERSION_0"));
        Assert.True(bakContent.Contains("VERSION_1"));
    }

    [Fact]
    public void UpdateInGameMenuSettings_CorruptedXmlFileExists_CreatesBackupOfCorruptedFileAndRestoresFreshXml()
    {
        var corruptXml = "<Settings><MenuKey>CORRUPTED_XML_WITHOUT_CLOSING_TAG";
        var settingsPath = CreateSettingsFile(@"scripts\RageCoop\Data\RageCoop.Client.Settings.xml", corruptXml);

        var update = new InGameMenuSettings { MenuKey = "F12", AccentColor = "#123456" };
        var backupPath = _modService.UpdateInGameMenuSettings(_tempDir, update);

        Assert.NotNull(backupPath);
        Assert.True(File.Exists(backupPath));

        var backupContent = File.ReadAllText(backupPath);
        Assert.Contains("CORRUPTED_XML_WITHOUT_CLOSING_TAG", backupContent);

        var doc = XDocument.Load(settingsPath);
        Assert.NotNull(doc.Root);

        var readBack = _modService.ReadInGameMenuSettings(_tempDir);
        Assert.Equal("F12", readBack.MenuKey);
        Assert.Equal("#123456", readBack.AccentColor);
    }
}
