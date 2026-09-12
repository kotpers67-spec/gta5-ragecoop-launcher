namespace GTA5RageCoopLauncher.Models;

public class NetworkAdapterInfo
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public bool IsVpn { get; set; }
    public string AdapterType { get; set; } = "";
    public string VpnType { get; set; } = "";

    public string DisplayName => IsVpn
        ? $"[VPN - {VpnType}] {Name} ({IpAddress})"
        : $"[{AdapterType}] {Name} ({IpAddress})";

    public override string ToString() => DisplayName;
}
