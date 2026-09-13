# Project: GTA 5 RageCoop Launcher Feature Expansion

## Architecture
The application is built with WinUI 3 (Windows App SDK 2.4, unpackaged, self-contained) on .NET 8 LTS (`net8.0-windows10.0.26100.0`), utilizing CommunityToolkit.Mvvm for MVVM architecture.
- **`GTA5RageCoopLauncher.Core`**: Business logic, mod installation, XML configuration management, network tunneling, and launcher settings serialization (`launcher_config.json`).
- **`GTA5RageCoopLauncher`**: WinUI 3 desktop presentation layer. `MainWindow` hosts `RootFrame`, custom title bar, and background composition visual layers. Views (`MainPage`, `DashboardPage`, `HostPage`, `PlayerPage`, `ModsPage`, `SettingsPage`, `LogsPage`) use transparent page backgrounds and `ModernCardStyle` for card containers.
- **`GTA5RageCoopLauncher.Tests`**: xUnit unit and integration test suite targeting .NET 8.
- **Composition Visuals**: Hardware-accelerated 60fps rendering using `Microsoft.UI.Composition` via `ElementCompositionPreview.SetElementChildVisual` on background Canvas.

## Feature Inventory
| # | Feature | Description | Milestone | Source |
|---|---------|-------------|-----------|--------|
| 1 | InGameMenuSettings Model | Model for MenuKey, FlipMenu, ThemePreset, AccentColor, Opacity, FontSize | M1 | ORIGINAL_REQUEST §R3 |
| 2 | ModService XML Update | Read & update RageCoop.Client.Settings.xml with MenuKey, FlipMenu, and theme styling nodes while preserving existing nodes | M1 | ORIGINAL_REQUEST §R3 |
| 3 | Core Menu Unit Tests | Unit tests verifying read, write, backup (.bak), and XML node preservation for in-game menu settings | M1 | ORIGINAL_REQUEST §R3, Acceptance Criteria |
| 4 | BackgroundEffectType Enum | Enum (Mica, NeonGtaPulse, LosSantosCinematic, Minimal) in Core LauncherConfig | M2 | ORIGINAL_REQUEST §R1 |
| 5 | NeonPulse Visual Manager | 60fps hardware-accelerated Microsoft.UI.Composition visual host with radial gradient orbs & floating micro-particles | M2 | ORIGINAL_REQUEST §R1, §R2 |
| 6 | MainWindow Dynamic Backdrop | Edge-to-edge background layer in MainWindow supporting Mica, NeonPulse, Cinematic, and Minimal modes with instant runtime switching | M2 | ORIGINAL_REQUEST §R1 |
| 7 | WCAG 2.1 AA Anti-Overlap Guard | High-opacity card backing in ModernCardStyle and scrim overlay to prevent particle contrast blow-through | M3 | ORIGINAL_REQUEST §R2 |
| 8 | Typography Containment | TextWrapping="Wrap" on all descriptive TextBlocks across all views to prevent clipping under high-DPI scaling | M3 | ORIGINAL_REQUEST §R2, AGENTS.md Rule 7 |
| 9 | Settings Background Switcher | SettingsPage ComboBox for dynamic background selection with instant live preview and auto-persistence to launcher_config.json | M3 | ORIGINAL_REQUEST §R1 |
| 10 | Settings In-Game Menu Controls | SettingsPage controls for MenuKey (F9/F11/F12), FlipMenu (Left vs Right anti-radar toggle), and Theme Presets | M3 | ORIGINAL_REQUEST §R3 |
| 11 | E2E Testing Suite | Multi-tier test suite covering configuration, XML serialization, and visual state management | E2E Track | Project Pattern |
| 12 | Final Verification & Packaging | 100% tests pass, portable dist and Inno Setup installer re-packaged, live UI execution verified | M4 | Acceptance Criteria, AGENTS.md Rule 6 |

## Milestones
| # | Name | Scope | Dependencies | Status |
|---|------|-------|-------------|--------|
| M1 | Core ModService & In-Game Menu XML | InGameMenuSettings model, LauncherConfig extensions, ModService read/update methods, unit tests | None | DONE |
| M2 | Background Effects Visual Engine | BackgroundEffectType enum, NeonPulseVisualManager (Composition 60fps), MainWindow background host & instant switching | M1 | DONE |
| M3 | UI Contrast, Anti-Overlap & Settings UI | ModernCardStyle WCAG 2.1 AA update, TextWrapping fixes, SettingsViewModel & SettingsPage controls | M1, M2 | IN_PROGRESS |
| E2E | E2E Testing Track | Requirement-driven test suite (Tiers 1-4) & TEST_READY.md | None (Parallel) | IN_PROGRESS |
| M4 | Final Milestone & Release Packaging | 100% E2E tests pass, Tier 5 adversarial hardening, clean dist & Inno Setup installer, live UI verification | M1, M2, M3, E2E | PLANNED |

## Interface Contracts
### `GTA5RageCoopLauncher.Core` ↔ Presentation Layer
```csharp
namespace GTA5RageCoopLauncher.Models;

public enum BackgroundEffectType
{
    Mica = 0,               // Native Windows 11 Mica
    NeonGtaPulse = 1,       // Dynamic neon particles & Los Santos Night live gradient
    LosSantosCinematic = 2, // Cinematic acrylic artwork
    Minimal = 3             // Effects Off / Clean solid dark
}

public class InGameMenuSettings
{
    public string MenuKey { get; set; } = "F9";
    public bool FlipMenu { get; set; } = false;
    public string ThemePreset { get; set; } = "Default";
    public string AccentColor { get; set; } = "#00FFCC";
    public double BackgroundOpacity { get; set; } = 0.85;
    public string FontSize { get; set; } = "Medium";
}

public interface IModService
{
    // Existing methods ...
    InGameMenuSettings ReadInGameMenuSettings(string gamePath);
    string? UpdateInGameMenuSettings(string gamePath, InGameMenuSettings menuSettings);
    string? UpdateClientSettings(string gamePath, string address, InGameMenuSettings? menuSettings = null);
}
```

### `MainWindow` ↔ Settings / ViewModels
```csharp
public partial class MainWindow : Window
{
    public void ApplyBackgroundEffect(BackgroundEffectType effect);
}
```

## Code Layout
- `F:\Projects\GTA5RageCoopLauncher.Core\Models\`: `InGameMenuSettings.cs`, `BackgroundEffectType.cs`, `LauncherConfig.cs`
- `F:\Projects\GTA5RageCoopLauncher.Core\Services\`: `IModService.cs`, `ModService.cs`
- `F:\Projects\GTA5RageCoopLauncher\Services\` or `Controls\`: `NeonPulseVisualManager.cs` / `NeonGtaPulseHost.xaml`
- `F:\Projects\GTA5RageCoopLauncher\`: `MainWindow.xaml`, `MainWindow.xaml.cs`, `MainPage.xaml`, `App.xaml`
- `F:\Projects\GTA5RageCoopLauncher\Views\`: `SettingsPage.xaml`, `DashboardPage.xaml`, `HostPage.xaml`, `PlayerPage.xaml`, `ModsPage.xaml`
- `F:\Projects\GTA5RageCoopLauncher\ViewModels\`: `SettingsViewModel.cs`
- `F:\Projects\GTA5RageCoopLauncher.Tests\`: `ModServiceTests.cs`, `InGameMenuSettingsTests.cs`, `BackgroundEffectTests.cs`
- `F:\Projects\GTA5RageCoopLauncher\installer\`: `GTA5RageCoopLauncher.iss`
- `F:\Projects\GTA5RageCoopLauncher\dist\`: Standalone portable publish directory
- `F:\Projects\GTA5RageCoopLauncher\release_output\`: Installer `.exe` and `.zip`
