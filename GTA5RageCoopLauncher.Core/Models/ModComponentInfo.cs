namespace GTA5RageCoopLauncher.Models;

public class ModComponentInfo
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsInstalled { get; set; }
    public string StatusText => IsInstalled ? "Установлен" : "Не найден";
    public string StatusColor => IsInstalled ? "#22C55E" : "#EF4444";
    public string DownloadUrl { get; set; } = "";
    public List<string> ExpectedFiles { get; set; } = new();
}
