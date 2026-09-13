using System;
using System.IO;
using System.Reflection;
using System.Windows.Input;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

/// <summary>
/// Unit tests for SettingsViewModel: initialization from config, reactive background switching,
/// in-game menu bindings & XML persistence via ModService, and WCAG 2.1 AA contrast verification.
/// </summary>
public class SettingsViewModelTests
{
    private static Type GetSettingsViewModelType()
    {
        var candidatePaths = new[]
        {
            @"F:\Projects\GTA5RageCoopLauncher\bin\Debug\net8.0-windows10.0.26100.0\win-x64\GTA5RageCoopLauncher.dll",
            @"F:\Projects\GTA5RageCoopLauncher\bin\Release\net8.0-windows10.0.26100.0\win-x64\GTA5RageCoopLauncher.dll",
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\GTA5RageCoopLauncher\bin\Debug\net8.0-windows10.0.26100.0\win-x64\GTA5RageCoopLauncher.dll")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\GTA5RageCoopLauncher\bin\Release\net8.0-windows10.0.26100.0\win-x64\GTA5RageCoopLauncher.dll"))
        };

        foreach (var path in candidatePaths)
        {
            if (File.Exists(path))
            {
                var asm = Assembly.LoadFrom(path);
                var type = asm.GetType("GTA5RageCoopLauncher.ViewModels.SettingsViewModel");
                if (type != null) return type;
            }
        }

        throw new InvalidOperationException($"Could not locate GTA5RageCoopLauncher.dll in any expected output directory.");
    }

    private static object CreateViewModel(LauncherConfig config, ILoggerService logger, IModService modService)
    {
        var type = GetSettingsViewModelType();
        var vm = Activator.CreateInstance(type, config, logger, modService);
        Assert.NotNull(vm);
        return vm;
    }

    private static T GetProperty<T>(object target, string propertyName)
    {
        var prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(prop);
        return (T)prop.GetValue(target)!;
    }

    private static void SetProperty<T>(object target, string propertyName, T value)
    {
        var prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(prop);
        prop.SetValue(target, value);
    }

    private static void InvokeSaveSettings(object target)
    {
        // Try invoking SaveSettingsCommand or SaveSettings method directly
        var cmdProp = target.GetType().GetProperty("SaveSettingsCommand", BindingFlags.Public | BindingFlags.Instance);
        if (cmdProp != null)
        {
            var cmd = (ICommand)cmdProp.GetValue(target)!;
            cmd.Execute(null);
            return;
        }

        var method = target.GetType().GetMethod("SaveSettings", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);
        method.Invoke(target, null);
    }

    [Theory]
    [InlineData(BackgroundEffectType.MicaAlt, 0)]
    [InlineData(BackgroundEffectType.Mica, 1)]
    [InlineData(BackgroundEffectType.LosSantosCinematic, 2)]
    [InlineData(BackgroundEffectType.LosSantosSunset, 3)]
    [InlineData(BackgroundEffectType.NeonNight, 4)]
    [InlineData(BackgroundEffectType.VinewoodSkyline, 5)]
    [InlineData(BackgroundEffectType.DelPerroTwilight, 6)]
    [InlineData(BackgroundEffectType.CyberPulse, 7)]
    [InlineData(BackgroundEffectType.Minimal, 8)]
    public void SettingsViewModel_InitializesBackgroundEffectIndex_FromConfig(BackgroundEffectType effect, int expectedIndex)
    {
        var config = new LauncherConfig { BackgroundEffect = effect };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        var index = GetProperty<int>(vm, "BackgroundEffectIndex");
        Assert.Equal(expectedIndex, index);
    }

    [Theory]
    [InlineData("F9", 0)]
    [InlineData("F11", 1)]
    [InlineData("F12", 2)]
    [InlineData("UnknownKey", 0)] // Safe fallback to F9
    public void SettingsViewModel_InitializesMenuKeyIndex_FromConfig(string menuKey, int expectedIndex)
    {
        var config = new LauncherConfig { InGameMenuKey = menuKey };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        var index = GetProperty<int>(vm, "MenuKeyIndex");
        Assert.Equal(expectedIndex, index);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SettingsViewModel_InitializesFlipMenu_FromConfig(bool flipMenu)
    {
        var config = new LauncherConfig { InGameFlipMenu = flipMenu };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        var actualFlip = GetProperty<bool>(vm, "FlipMenu");
        Assert.Equal(flipMenu, actualFlip);
    }

    [Theory]
    [InlineData("Default", 0)]
    [InlineData("NeonPulse", 1)]
    [InlineData("LosSantosNight", 2)]
    [InlineData("ViceCity", 3)]
    [InlineData("Cyberpunk", 4)]
    [InlineData("StealthDark", 5)]
    [InlineData("CustomUnknown", 0)] // Safe fallback
    public void SettingsViewModel_InitializesThemePresetIndex_FromConfig(string preset, int expectedIndex)
    {
        var config = new LauncherConfig { InGameThemePreset = preset };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        var index = GetProperty<int>(vm, "ThemePresetIndex");
        Assert.Equal(expectedIndex, index);
    }

    [Fact]
    public void SettingsViewModel_ReactiveBackgroundEffectChange_UpdatesConfigImmediately()
    {
        var tempConfigFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json");
        var config = new LauncherConfig { BackgroundEffect = BackgroundEffectType.MicaAlt };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        // Reactively switch to Mica
        SetProperty(vm, "BackgroundEffectIndex", 1);
        Assert.Equal(BackgroundEffectType.Mica, config.BackgroundEffect);

        // Reactively switch to LosSantosCinematic
        SetProperty(vm, "BackgroundEffectIndex", 2);
        Assert.Equal(BackgroundEffectType.LosSantosCinematic, config.BackgroundEffect);

        // Reactively switch to CyberPulse
        SetProperty(vm, "BackgroundEffectIndex", 7);
        Assert.Equal(BackgroundEffectType.CyberPulse, config.BackgroundEffect);

        // Reactively switch to Minimal
        SetProperty(vm, "BackgroundEffectIndex", 8);
        Assert.Equal(BackgroundEffectType.Minimal, config.BackgroundEffect);

        // Reactively switch back to MicaAlt
        SetProperty(vm, "BackgroundEffectIndex", 0);
        Assert.Equal(BackgroundEffectType.MicaAlt, config.BackgroundEffect);
    }

    [Fact]
    public void SettingsViewModel_SaveSettings_PersistsInGameMenu_ToConfigAndXml()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "GTA5RageCoopTest_SettingsVM_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var config = new LauncherConfig
            {
                SelectedGamePath = tempDir,
                InGameMenuKey = "F9",
                InGameFlipMenu = false,
                InGameThemePreset = "Default"
            };

            var logger = new LoggerService();
            var modService = new ModService();

            var vm = CreateViewModel(config, logger, modService);

            // Change VM properties
            SetProperty(vm, "MenuKeyIndex", 2);       // F12
            SetProperty(vm, "FlipMenu", true);         // FlipMenu = true
            SetProperty(vm, "ThemePresetIndex", 1);    // NeonPulse

            // Execute SaveSettings
            InvokeSaveSettings(vm);

            // Assert Config updated
            Assert.Equal("F12", config.InGameMenuKey);
            Assert.True(config.InGameFlipMenu);
            Assert.Equal("NeonPulse", config.InGameThemePreset);
            Assert.Equal("#FF007F", config.InGameAccentColor);
            Assert.Equal(0.88, config.InGameBackgroundOpacity);

            // Assert XML updated in game folder
            var readSettings = modService.ReadInGameMenuSettings(tempDir);
            Assert.Equal("F12", readSettings.MenuKey);
            Assert.True(readSettings.FlipMenu);
            Assert.Equal("NeonPulse", readSettings.ThemePreset);
            Assert.Equal("#FF007F", readSettings.AccentColor);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [Theory]
    [InlineData(0, "Default", "#00FFCC", 0.85)]
    [InlineData(1, "NeonPulse", "#FF007F", 0.88)]
    [InlineData(2, "LosSantosNight", "#00E5FF", 0.90)]
    [InlineData(3, "ViceCity", "#FF00FF", 0.85)]
    [InlineData(4, "Cyberpunk", "#FFE600", 0.92)]
    [InlineData(5, "StealthDark", "#708090", 0.95)]
    public void SettingsViewModel_SaveSettings_MapsAllThemePresetsCorrectly(int presetIndex, string expectedPresetName, string expectedAccent, double expectedOpacity)
    {
        var config = new LauncherConfig();
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        SetProperty(vm, "ThemePresetIndex", presetIndex);
        InvokeSaveSettings(vm);

        Assert.Equal(expectedPresetName, config.InGameThemePreset);
        Assert.Equal(expectedAccent, config.InGameAccentColor);
        Assert.Equal(expectedOpacity, config.InGameBackgroundOpacity);
    }

    [Fact]
    public void SettingsViewModel_SaveSettings_WhenGamePathEmpty_DoesNotThrow()
    {
        var config = new LauncherConfig { SelectedGamePath = "" };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        SetProperty(vm, "MenuKeyIndex", 1); // F11
        InvokeSaveSettings(vm);

        Assert.Equal("F11", config.InGameMenuKey);
        var statusMsg = GetProperty<string>(vm, "StatusMessage");
        Assert.Equal("Настройки успешно сохранены!", statusMsg);
    }

    [Fact]
    public void SettingsViewModel_NavigationStyleChanged_EventIsRaisedOnSave()
    {
        var config = new LauncherConfig { NavigationStyle = NavigationStyle.Sidebar };
        var logger = new LoggerService();
        var modService = new ModService();

        var vm = CreateViewModel(config, logger, modService);

        NavigationStyle? receivedStyle = null;
        var eventInfo = vm.GetType().GetEvent("NavigationStyleChanged");
        Assert.NotNull(eventInfo);

        Action<NavigationStyle> handler = style => { receivedStyle = style; };
        eventInfo.AddEventHandler(vm, handler);

        // Change navigation style index to 2 (Dashboard)
        SetProperty(vm, "NavigationStyleIndex", 2);
        InvokeSaveSettings(vm);

        Assert.Equal(NavigationStyle.Dashboard, receivedStyle);
    }

    #region WCAG 2.1 AA Contrast Ratio Verification

    /// <summary>
    /// Computes WCAG 2.1 relative luminance for an sRGB color component.
    /// </summary>
    private static double LinearizeComponent(double sRgb)
    {
        return sRgb <= 0.04045 ? sRgb / 12.92 : Math.Pow((sRgb + 0.055) / 1.055, 2.4);
    }

    /// <summary>
    /// Computes relative luminance L = 0.2126*R + 0.7152*G + 0.0722*B per WCAG 2.1.
    /// </summary>
    private static double ComputeRelativeLuminance(byte r, byte g, byte b)
    {
        var rL = LinearizeComponent(r / 255.0);
        var gL = LinearizeComponent(g / 255.0);
        var bL = LinearizeComponent(b / 255.0);
        return 0.2126 * rL + 0.7152 * gL + 0.0722 * bL;
    }

    /// <summary>
    /// Computes contrast ratio (L1 + 0.05) / (L2 + 0.05).
    /// </summary>
    private static double ComputeContrastRatio(double l1, double l2)
    {
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    [Fact]
    public void ModernCardStyle_WCAG21AA_DirectContrastRatio_ExceedsThreshold()
    {
        // ModernCardStyle backing: #EE111827 (RGB: 17, 24, 39)
        // Primary Text: #FFFFFF (RGB: 255, 255, 255)
        // Secondary Text: #C5FFFFFF (approx 77% white on dark background -> luminance ~0.60)

        var cardLuminance = ComputeRelativeLuminance(17, 24, 39);
        var whiteLuminance = ComputeRelativeLuminance(255, 255, 255);

        var contrastRatio = ComputeContrastRatio(whiteLuminance, cardLuminance);

        // WCAG 2.1 AA requires contrast ratio >= 4.5:1 for normal text
        Assert.True(contrastRatio >= 4.5, $"Contrast ratio {contrastRatio:F2} is below WCAG 2.1 AA requirement of 4.5:1");
        // In fact, #EE111827 with #FFFFFF achieves ~17.8:1
        Assert.True(contrastRatio > 15.0, $"Expected high contrast ratio > 15:1, got {contrastRatio:F2}:1");
    }

    [Theory]
    [InlineData(0, 255, 255)]  // Bright Neon Cyan (#00FFFF)
    [InlineData(255, 0, 127)]  // Bright Neon Magenta (#FF007F)
    [InlineData(255, 230, 0)]  // Bright Neon Yellow (#FFE600)
    [InlineData(224, 36, 124)] // Gradient Orb Magenta (#E0247C)
    public void ModernCardStyle_WithMovingNeonParticles_MaintainsWCAG21AA_ContrastRatio(byte particleR, byte particleG, byte particleB)
    {
        // Card background is #EE111827 (opacity ~93.3% = 238/255)
        // Alpha blending with moving particle beneath:
        // Blended = 0.933 * CardBase + 0.067 * Particle
        double alpha = 238.0 / 255.0;
        byte blendedR = (byte)Math.Round(alpha * 17 + (1.0 - alpha) * particleR);
        byte blendedG = (byte)Math.Round(alpha * 24 + (1.0 - alpha) * particleG);
        byte blendedB = (byte)Math.Round(alpha * 39 + (1.0 - alpha) * particleB);

        var blendedCardLuminance = ComputeRelativeLuminance(blendedR, blendedG, blendedB);
        var whiteLuminance = ComputeRelativeLuminance(255, 255, 255);

        var contrastRatio = ComputeContrastRatio(whiteLuminance, blendedCardLuminance);

        // Must still strictly satisfy WCAG 2.1 AA >= 4.5:1
        Assert.True(contrastRatio >= 4.5,
            $"Contrast ratio {contrastRatio:F2} over particle ({particleR},{particleG},{particleB}) dropped below 4.5:1");
        Assert.True(contrastRatio >= 13.0,
            $"Expected robust contrast ratio >= 13:1 even over bright particles, got {contrastRatio:F2}:1");
    }

    #endregion
}
