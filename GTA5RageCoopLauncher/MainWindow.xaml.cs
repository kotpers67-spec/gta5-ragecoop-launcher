using System;
using System.IO;
using GTA5RageCoopLauncher.Models;
using GTA5RageCoopLauncher.Services;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace GTA5RageCoopLauncher;

/// <summary>
/// The application window. This hosts a Frame that displays pages. Add your
/// UI and logic to MainPage.xaml / MainPage.xaml.cs instead of here so you
/// can use Page features such as navigation events and the Loaded lifecycle.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly NeonPulseVisualManager _neonManager;

    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Title = "GTA V RAGECOOP Launcher";

        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (File.Exists(iconPath))
            {
                AppWindow.SetIcon(iconPath);
            }
        }
        catch
        {
            // Ignore icon setting failures on custom platforms
        }

        // Initialize dynamic neon pulse compositor visual manager
        _neonManager = new NeonPulseVisualManager(NeonPulseCanvas);

        if (Content is FrameworkElement rootElement)
        {
            rootElement.Loaded += (s, e) =>
            {
                _neonManager.Resize(rootElement.ActualWidth, rootElement.ActualHeight);
                ApplySavedBackgroundEffect();
            };
        }

        this.SizeChanged += (sender, args) =>
        {
            _neonManager.Resize(args.Size.Width, args.Size.Height);
        };

        this.Closed += (sender, args) =>
        {
            _neonManager.Dispose();
        };

        // Initial application of backdrop from config
        ApplySavedBackgroundEffect();

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(MainPage));
    }

    private void ApplySavedBackgroundEffect()
    {
        try
        {
            var effect = BackgroundEffectType.Mica;
            if (App.Current?.MainVm?.Config != null)
            {
                effect = App.Current.MainVm.Config.BackgroundEffect;
            }
            else
            {
                var configPath = Path.Combine(AppContext.BaseDirectory, "launcher_config.json");
                var config = LauncherConfig.Load(configPath);
                effect = config.BackgroundEffect;
            }
            ApplyBackgroundEffect(effect);
        }
        catch
        {
            ApplyBackgroundEffect(BackgroundEffectType.Mica);
        }
    }

    public void ApplyBackgroundEffect(BackgroundEffectType effect)
    {
        switch (effect)
        {
            case BackgroundEffectType.Mica:
                this.SystemBackdrop = new MicaBackdrop
                {
                    Kind = MicaKind.Base
                };
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                CinematicBackgroundGrid.Visibility = Visibility.Collapsed;
                NeonPulseCanvas.Visibility = Visibility.Collapsed;
                _neonManager.Stop();
                break;

            case BackgroundEffectType.NeonGtaPulse:
                this.SystemBackdrop = null;
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                CinematicBackgroundGrid.Visibility = Visibility.Collapsed;
                NeonPulseCanvas.Visibility = Visibility.Visible;
                if (Content is FrameworkElement root)
                {
                    _neonManager.Resize(root.ActualWidth > 0 ? root.ActualWidth : 1280, root.ActualHeight > 0 ? root.ActualHeight : 800);
                }
                _neonManager.Start();
                break;

            case BackgroundEffectType.LosSantosCinematic:
                this.SystemBackdrop = null;
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                CinematicBackgroundGrid.Visibility = Visibility.Visible;
                NeonPulseCanvas.Visibility = Visibility.Collapsed;
                _neonManager.Stop();
                break;

            case BackgroundEffectType.Minimal:
            default:
                this.SystemBackdrop = null;
                MinimalBackgroundBorder.Visibility = Visibility.Visible;
                CinematicBackgroundGrid.Visibility = Visibility.Collapsed;
                NeonPulseCanvas.Visibility = Visibility.Collapsed;
                _neonManager.Stop();
                break;
        }
    }

    public async System.Threading.Tasks.Task ShowFriendConnectDialogAsync(GTA5RageCoopLauncher.Services.DeepLinkInfo info)
    {
        try
        {
            var dialog = new Views.FriendConnectDialog(
                info,
                App.Current.MainVm.GameService,
                App.Current.MainVm.ModService,
                App.Current.MainVm.Logger);
            dialog.XamlRoot = Content.XamlRoot;
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            App.Current.MainVm.Logger.Log($"Ошибка отображения диалога подключения: {ex.Message}", "ERROR");
        }
    }
}
