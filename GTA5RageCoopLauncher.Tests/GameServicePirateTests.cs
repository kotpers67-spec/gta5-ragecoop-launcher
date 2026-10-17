using System;
using System.IO;
using GTA5RageCoopLauncher.Services;
using Xunit;

namespace GTA5RageCoopLauncher.Tests;

public class GameServicePirateTests : IDisposable
{
    private readonly string _tempDir;
    private readonly GameService _service;

    public GameServicePirateTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "GTA5_Test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _service = new GameService();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public void IsPiratedCopy_Returns_True_When_CrackFile_Present()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");
        File.WriteAllText(Path.Combine(_tempDir, "steam_emu.ini"), "[Settings]");

        var isPirate = _service.IsPiratedCopy(_tempDir);
        Assert.True(isPirate);
    }

    [Fact]
    public void IsPiratedCopy_Returns_True_When_Only_GTA5Exe_Present()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");

        var isPirate = _service.IsPiratedCopy(_tempDir);
        Assert.True(isPirate);
    }

    [Fact]
    public void IsPiratedCopy_Returns_False_When_Standard_Files_Without_Crack()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");
        File.WriteAllText(Path.Combine(_tempDir, "PlayGTAV.exe"), "");

        var isPirate = _service.IsPiratedCopy(_tempDir);
        Assert.False(isPirate);
    }

    [Fact]
    public void GetGameExecutable_Prioritizes_GTA5Exe_On_PiratedCopy()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");
        File.WriteAllText(Path.Combine(_tempDir, "PlayGTAV.exe"), "");
        File.WriteAllText(Path.Combine(_tempDir, "steam_emu.ini"), "");

        var exe = _service.GetGameExecutable(_tempDir);
        Assert.NotNull(exe);
        Assert.EndsWith("GTA5.exe", exe, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetGameExecutable_Prioritizes_PlayGTAVExe_On_OfficialCopy()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");
        File.WriteAllText(Path.Combine(_tempDir, "PlayGTAV.exe"), "");

        var exe = _service.GetGameExecutable(_tempDir);
        Assert.NotNull(exe);
        Assert.EndsWith("PlayGTAV.exe", exe, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LaunchGame_Creates_CommandLineTxt_With_BattlEye_Bypass()
    {
        File.WriteAllText(Path.Combine(_tempDir, "GTA5.exe"), "");

        // Calling LaunchGame with non-executable dummy may fail process start, but commandline.txt must be generated
        _service.LaunchGame(_tempDir, out _);

        var cmdFile = Path.Combine(_tempDir, "commandline.txt");
        Assert.True(File.Exists(cmdFile));
        var content = File.ReadAllText(cmdFile);
        Assert.Contains("-nobattleye", content);
        Assert.Contains("-scOfflineOnly", content);
    }
}
