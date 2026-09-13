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
        Assert.Equal(0, (int)BackgroundEffectType.Mica);
        Assert.Equal(1, (int)BackgroundEffectType.NeonGtaPulse);
        Assert.Equal(2, (int)BackgroundEffectType.LosSantosCinematic);
        Assert.Equal(3, (int)BackgroundEffectType.Minimal);

        Assert.Equal(BackgroundEffectType.Mica, (BackgroundEffectType)0);
        Assert.Equal(BackgroundEffectType.NeonGtaPulse, (BackgroundEffectType)1);
        Assert.Equal(BackgroundEffectType.LosSantosCinematic, (BackgroundEffectType)2);
        Assert.Equal(BackgroundEffectType.Minimal, (BackgroundEffectType)3);

        var names = Enum.GetNames<BackgroundEffectType>();
        Assert.Equal(4, names.Length);
        Assert.Contains("Mica", names);
        Assert.Contains("NeonGtaPulse", names);
        Assert.Contains("LosSantosCinematic", names);
        Assert.Contains("Minimal", names);
    }

    [Theory]
    [InlineData("Mica", BackgroundEffectType.Mica)]
    [InlineData("NeonGtaPulse", BackgroundEffectType.NeonGtaPulse)]
    [InlineData("LosSantosCinematic", BackgroundEffectType.LosSantosCinematic)]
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
    public void LauncherConfig_DefaultBackgroundEffect_IsMica()
    {
        var config = new LauncherConfig();
        Assert.Equal(BackgroundEffectType.Mica, config.BackgroundEffect);
    }

    [Theory]
    [InlineData(BackgroundEffectType.Mica)]
    [InlineData(BackgroundEffectType.NeonGtaPulse)]
    [InlineData(BackgroundEffectType.LosSantosCinematic)]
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
    [InlineData(BackgroundEffectType.Mica, 0)]
    [InlineData(BackgroundEffectType.NeonGtaPulse, 1)]
    [InlineData(BackgroundEffectType.LosSantosCinematic, 2)]
    [InlineData(BackgroundEffectType.Minimal, 3)]
    public void LauncherConfig_JsonSerialization_RoundtripsNumeric(BackgroundEffectType effect, int expectedInt)
    {
        var original = new LauncherConfig { BackgroundEffect = effect };
        var json = JsonSerializer.Serialize(original);

        Assert.Contains($"\"BackgroundEffect\":{expectedInt}", json);

        var deserialized = JsonSerializer.Deserialize<LauncherConfig>(json);
        Assert.NotNull(deserialized);
        Assert.Equal(effect, deserialized.BackgroundEffect);
    }

    [Theory]
    [InlineData("{\"BackgroundEffect\": 0}", BackgroundEffectType.Mica)]
    [InlineData("{\"BackgroundEffect\": 1}", BackgroundEffectType.NeonGtaPulse)]
    [InlineData("{\"BackgroundEffect\": 2}", BackgroundEffectType.LosSantosCinematic)]
    [InlineData("{\"BackgroundEffect\": 3}", BackgroundEffectType.Minimal)]
    [InlineData("{\"backgroundeffect\": 1}", BackgroundEffectType.NeonGtaPulse)]
    [InlineData("{\"BACKGROUNDEFFECT\": 2}", BackgroundEffectType.LosSantosCinematic)]
    public void LauncherConfig_JsonDeserialization_ParsesVariousNumericPayloads(string json, BackgroundEffectType expected)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var config = JsonSerializer.Deserialize<LauncherConfig>(json, options);

        Assert.NotNull(config);
        Assert.Equal(expected, config.BackgroundEffect);
    }

    [Fact]
    public void LauncherConfig_JsonDeserialization_MissingField_DefaultsToMica()
    {
        var json = "{\"DefaultPort\": 4499, \"Theme\": \"Dark\"}";
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var config = JsonSerializer.Deserialize<LauncherConfig>(json, options);

        Assert.NotNull(config);
        Assert.Equal(BackgroundEffectType.Mica, config.BackgroundEffect);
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
    public void LauncherConfig_Load_NonExistentFile_FallsBackToDefaultMica()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "does_not_exist_" + Guid.NewGuid().ToString("N") + ".json");
        var loaded = LauncherConfig.Load(nonExistentPath);

        Assert.NotNull(loaded);
        Assert.Equal(BackgroundEffectType.Mica, loaded.BackgroundEffect);
    }

    [Fact]
    public void LauncherConfig_Load_CorruptedJsonFile_FallsBackToDefaultMica()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_corrupt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);

        try
        {
            var configPath = Path.Combine(tmp, "launcher_config.json");
            File.WriteAllText(configPath, "{ invalid json corrupt content !!! }");

            var loaded = LauncherConfig.Load(configPath);
            Assert.NotNull(loaded);
            Assert.Equal(BackgroundEffectType.Mica, loaded.BackgroundEffect);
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
    public void LauncherConfig_Load_EmptyFile_FallsBackToDefaultMica()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ragecoop_empty_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);

        try
        {
            var configPath = Path.Combine(tmp, "launcher_config.json");
            File.WriteAllText(configPath, "");

            var loaded = LauncherConfig.Load(configPath);
            Assert.NotNull(loaded);
            Assert.Equal(BackgroundEffectType.Mica, loaded.BackgroundEffect);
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
            var cfg = new LauncherConfig { BackgroundEffect = BackgroundEffectType.NeonGtaPulse };
            cfg.Save(configPath);

            Assert.True(File.Exists(configPath));
            var loaded = LauncherConfig.Load(configPath);
            Assert.Equal(BackgroundEffectType.NeonGtaPulse, loaded.BackgroundEffect);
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
