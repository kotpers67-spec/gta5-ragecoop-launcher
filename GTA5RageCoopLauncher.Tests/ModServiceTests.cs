using System;
using System.IO;
using System.Xml.Linq;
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
}
