namespace GTA5RageCoopLauncher.Models;

public class InGameMenuSettings
{
    public string MenuKey { get; set; } = "F9";
    public bool FlipMenu { get; set; } = false;
    public string ThemePreset { get; set; } = "Default";
    public string AccentColor { get; set; } = "#00FFCC";
    public double BackgroundOpacity { get; set; } = 0.85;
    public string FontSize { get; set; } = "Medium";
}
