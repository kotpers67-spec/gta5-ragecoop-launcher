using System;
using System.IO;
using System.Text.Json;
using GTA5RageCoopLauncher.Models;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

/// <summary>
/// Unit tests for BackgroundEffectType enum, LauncherConfig integration,
/// JSON serialization/deserialization, and fallback behaviors.
/// </summary>
public class BackgroundEffectTests
{
    [Fact]
    public void BackgroundEffectType_EnumValuesAndIntegerMapping_AreExact()
    {
        Assert.Equal(0, (int)BackgroundEffectType.MicaAlt);
        Assert.Equal(1, (int)BackgroundEffectType.Mica);
        Assert.Equal(2, (int)BackgroundEffectType.LosSantosCinematic);
        Assert.Equal(3, (int)BackgroundEffectType.LosSantosSunset);
        Assert.Equal(4, (int)BackgroundEffectType.NeonNight);
        Assert.Equal(5, (int)BackgroundEffectType.VinewoodSkyline);
        Assert.Equal(6, (int)BackgroundEffectType.DelPerroTwilight);
        Assert.Equal(7, (int)BackgroundEffectType.CyberPulse);
        Assert.Equal(8, (int)BackgroundEffectType.Minimal);

        Assert.Equal(BackgroundEffectType.MicaAlt, (BackgroundEffectType)0);
        Assert.Equal(BackgroundEffectType.Mica, (BackgroundEffectType)1);
        Assert.Equal(BackgroundEffectType.LosSantosCinematic, (BackgroundEffectType)2);
        Assert.Equal(BackgroundEffectType.LosSantosSunset, (BackgroundEffectType)3);
        Assert.Equal(BackgroundEffectType.NeonNight, (BackgroundEffectType)4);
        Assert.Equal(BackgroundEffectType.VinewoodSkyline, (BackgroundEffectType)5);
        Assert.Equal(BackgroundEffectType.DelPerroTwilight, (BackgroundEffectType)6);
        Assert.Equal(BackgroundEffectType.CyberPulse, (BackgroundEffectType)7);
        Assert.Equal(BackgroundEffectType.Minimal, (BackgroundEffectType)8);

        var names = Enum.GetNames<BackgroundEffectType>();
        Assert.Equal(9, names.Length);
        Assert.Contains("MicaAlt", names);
        Assert.Contains("Mica", names);
        Assert.Contains("LosSantosCinematic", names);
        Assert.Contains("LosSantosSunset", names);
        Assert.Contains("NeonNight", names);
        Assert.Contains("VinewoodSkyline", names);
        Assert.Contains("DelPerroTwilight", names);
        Assert.Contains("CyberPulse", names);
        Assert.Contains("Minimal", names);
    }

    [Theory]
    [InlineData("MicaAlt", BackgroundEffectType.MicaAlt)]
    [InlineData("Mica", BackgroundEffectType.Mica)]
    [InlineData("LosSantosCinematic", BackgroundEffectType.LosSantosCinematic)]
    [InlineData("LosSantosSunset", BackgroundEffectType.LosSantosSunset)]
    [InlineData("NeonNight", BackgroundEffectType.NeonNight)]
    [InlineData("VinewoodSkyline", BackgroundEffectType.VinewoodSkyline)]
    [InlineData("DelPerroTwilight", BackgroundEffectType.DelPerroTwilight)]
    [InlineData("CyberPulse", BackgroundEffectType.CyberPulse)]
    [InlineData("Minimal", BackgroundEffectType.Minimal)]
    public void BackgroundEffectType_Parse_WorksForValidNames(string name, BackgroundEffectType expected)
    {
        var parsed = Enum.Parse<BackgroundEffectType>(name);
        Assert.Equal(expected, parsed);

        var success = Enum.TryParse<BackgroundEffectType>(name, true, out var tryParsed);
        Assert.True(success);
        Assert.Equal(expected, tryParsed);
    }

    [Fact]
    public void LauncherConfig_DefaultBackgroundEffect_IsMicaAlt()
    {
        var config = new LauncherConfig();
        Assert.Equal(BackgroundEffectType.MicaAlt, config.BackgroundEffect);
        Assert.Equal(0.60, config.BackgroundDimming);
    }

    [Theory]
    [InlineData(BackgroundEffectType.MicaAlt)]
    [InlineData(BackgroundEffectType.Mica)]
    [InlineData(BackgroundEffectType.LosSantosCinematic)]
    [InlineData(BackgroundEffectType.LosSantosSunset)]
    [InlineData(BackgroundEffectType.NeonNight)]
    [InlineData(BackgroundEffectType.VinewoodSkyline)]
    [InlineData(BackgroundEffectType.DelPerroTwilight)]
    [InlineData(BackgroundEffectType.CyberPulse)]
    [InlineData(BackgroundEffectType.Minimal)]
    public void LauncherConfig_CanSetAndGet_AllBackgroundEffectTypes(BackgroundEffectType effect)
    {
        var config = new LauncherConfig
        {
            BackgroundEffect = effect
        };

        Assert.Equal(effect, config.BackgroundEffect);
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
    public void LauncherConfig_JsonSerialization_RoundtripsNumeric(BackgroundEffectType effect, int expectedInt)
    {
        var original = new LauncherConfig { BackgroundEffect = effect, BackgroundDimming = 0.75 };
        var json = JsonSerializer.Serialize(original);

        Assert.Contains($"\"BackgroundEffect\":{expectedInt}", json);
        Assert.Contains("\"BackgroundDimming\":0.75", json);

        var deserialized = JsonSerializer.Deserialize<LauncherConfig>(json);
        Assert.NotNull(deserialized);
        Assert.Equal(effect, deserialized.BackgroundEffect);
        Assert.Equal(0.75, deserialized.BackgroundDimming);
    }

    [Theory]
    [InlineData("{\"BackgroundEffect\": 0}", BackgroundEffectType.MicaAlt)]
    [InlineData("{\"BackgroundEffect\": 1}", BackgroundEffectType.Mica)]
    [InlineData("{\"BackgroundEffect\": 2}", BackgroundEffectType.LosSantosCinematic)]
    [InlineData("{\"BackgroundEffect\": 3}", BackgroundEffectType.LosSantosSunset)]
    [InlineData("{\"BackgroundEffect\": 4}", BackgroundEffectType.NeonNight)]
    [InlineData("{\"BackgroundEffect\": 5}", BackgroundEffectType.VinewoodSkyline)]
    [InlineData("{\"BackgroundEffect\": 6}", BackgroundEffectType.DelPerroTwilight)]
    [InlineData("{\"BackgroundEffect\": 7}", BackgroundEffectType.CyberPulse)]
    [InlineData("{\"BackgroundEffect\": 8}", BackgroundEffectType.Minimal)]
    public void LauncherConfig_JsonDeserialization_ParsesVariousNumericPayloads(string json, BackgroundEffectType expected)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var config = JsonSerializer.Deserialize<LauncherConfig>(json, options);

        Assert.NotNull(config);
        Assert.Equal(expected, config.BackgroundEffect);
    }

    [Fact]
    public void LauncherConfig_JsonDeserialization_MissingField_DefaultsToMicaAlt()
    {
        var json = "{\"DefaultPort\": 4499, \"Theme\": \"Dark\"}";
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var config = JsonSerializer.Deserialize<LauncherConfig>(json, options);

        Assert.NotNull(config);
        Assert.Equal(BackgroundEffectType.MicaAlt, config.BackgroundEffect);
    }

    [Fact]
    public void LauncherConfig_SaveAndLoad_PreservesBackgroundEffect()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_bg_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);

        try
        {
            var configPath = Path.Combine(tmp, "launcher_config.json");

            foreach (BackgroundEffectType effect in Enum.GetValues<BackgroundEffectType>())
            {
                var cfg = new LauncherConfig
                {
                    BackgroundEffect = effect,
                    DefaultPort = 5000 + (int)effect
                };

                cfg.Save(configPath);
                Assert.True(File.Exists(configPath));

                var loaded = LauncherConfig.Load(configPath);
                Assert.Equal(effect, loaded.BackgroundEffect);
                Assert.Equal(5000 + (int)effect, loaded.DefaultPort);
            }
        }
        finally
        {
            if (Directory.Exists(tmp))
            {
                Directory.Delete(tmp, true);
            }
        }
    }

    [Fact]
    public void LauncherConfig_Load_NonExistentFile_FallsBackToDefaultMicaAlt()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "does_not_exist_" + Guid.NewGuid().ToString("N") + ".json");
        var loaded = LauncherConfig.Load(nonExistentPath);

        Assert.NotNull(loaded);
        Assert.Equal(BackgroundEffectType.MicaAlt, loaded.BackgroundEffect);
    }

    [Fact]
    public void LauncherConfig_Load_CorruptedJsonFile_FallsBackToDefaultMicaAlt()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_corrupt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);

        try
        {
            var configPath = Path.Combine(tmp, "launcher_config.json");
            File.WriteAllText(configPath, "{ invalid json corrupt content !!! }");

            var loaded = LauncherConfig.Load(configPath);
            Assert.NotNull(loaded);
            Assert.Equal(BackgroundEffectType.MicaAlt, loaded.BackgroundEffect);
        }
        finally
        {
            if (Directory.Exists(tmp))
            {
                Directory.Delete(tmp, true);
            }
        }
    }

    [Fact]
    public void LauncherConfig_Load_EmptyFile_FallsBackToDefaultMicaAlt()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_empty_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);

        try
        {
            var configPath = Path.Combine(tmp, "launcher_config.json");
            File.WriteAllText(configPath, "");

            var loaded = LauncherConfig.Load(configPath);
            Assert.NotNull(loaded);
            Assert.Equal(BackgroundEffectType.MicaAlt, loaded.BackgroundEffect);
        }
        finally
        {
            if (Directory.Exists(tmp))
            {
                Directory.Delete(tmp, true);
            }
        }
    }

    [Fact]
    public void LauncherConfig_Save_ToDirectoryAutoCreatesPath()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_nested_" + Guid.NewGuid().ToString("N"), "sub1", "sub2");
        var configPath = Path.Combine(tmp, "launcher_config.json");

        try
        {
            var cfg = new LauncherConfig { BackgroundEffect = BackgroundEffectType.CyberPulse };
            cfg.Save(configPath);

            Assert.True(File.Exists(configPath));
            var loaded = LauncherConfig.Load(configPath);
            Assert.Equal(BackgroundEffectType.CyberPulse, loaded.BackgroundEffect);
        }
        finally
        {
            var topDir = Path.Combine(Path.GetTempPath(), Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(tmp))!));
            if (Directory.Exists(topDir))
            {
                Directory.Delete(topDir, true);
            }
        }
    }
}
