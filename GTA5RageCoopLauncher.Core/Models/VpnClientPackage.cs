namespace GTA5RageCoopLauncher.Models;

public class VpnClientPackage
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string InstallerFileName { get; set; } = "";
    public string InstalledProcessName { get; set; } = "";
    public string[] InstalledExeCandidates { get; set; } = Array.Empty<string>();
    public string DownloadUrl { get; set; } = "";
    public string WebSiteUrl { get; set; } = "";
    public bool IsInstalled { get; set; }
    public bool IsInstallerAvailable { get; set; }
    public string StatusText => IsInstalled ? "Установлен на ПК" : (IsInstallerAvailable ? "Вшит в лаунчер (готов к установке)" : "Доступен онлайн");
}
