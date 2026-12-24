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

        if (Content is FrameworkElement rootElement)
        {
            rootElement.Loaded += (s, e) =>
            {
                ApplySavedBackgroundEffect();
            };
        }

        // Initial application of backdrop from config
        ApplySavedBackgroundEffect();

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(MainPage));
        App.Telemetry.PreferenceChanged += RefreshTelemetryNotice; RefreshTelemetryNotice(); _ = CheckReleaseNotificationAsync();
        this.Closed += (_, _) => App.Telemetry.PreferenceChanged -= RefreshTelemetryNotice;
    }

    private async System.Threading.Tasks.Task CheckReleaseNotificationAsync()
    {
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "2.1.1";
        var newer = await ReleaseChecker.CheckAsync(version);
        if (newer != null) { ReleaseNotice.Message = "Доступна версия " + newer + ". Установка вручную с официальной страницы GitHub."; ReleaseNotice.IsOpen = true; }
    }
    private async void OpenReleasePage_Click(object sender, RoutedEventArgs e) => await Windows.System.Launcher.LaunchUriAsync(new Uri(ReleaseChecker.ReleasesPage));
    private void RefreshTelemetryNotice()
    {
        var t = App.Telemetry;
        DiagnosticFirstRunNotice.Visibility = t.Configured && t.Decision == TelemetryDecision.Unknown ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticFirstRunDestination.Text = "Получатель: " + t.Destination;
        DiagnosticFirstRunError.Visibility = t.LastPreferenceSaved ? Visibility.Collapsed : Visibility.Visible;
    }
    private void DiagnosticAllow_Click(object sender, RoutedEventArgs e) => App.Telemetry.SetEnabled(true);
    private void DiagnosticDecline_Click(object sender, RoutedEventArgs e) => App.Telemetry.SetEnabled(false);
    private void ApplySavedBackgroundEffect()
    {
        try
        {
            var effect = BackgroundEffectType.MicaAlt;
            double dimming = 0.60;
            if (App.Current?.MainVm?.Config != null)
            {
                effect = App.Current.MainVm.Config.BackgroundEffect;
                dimming = App.Current.MainVm.Config.BackgroundDimming;
            }
            else
            {
                var configPath = Path.Combine(AppContext.BaseDirectory, "launcher_config.json");
                var config = LauncherConfig.Load(configPath);
                effect = config.BackgroundEffect;
                dimming = config.BackgroundDimming;
            }
            ApplyBackgroundEffect(effect, dimming);
        }
        catch
        {
            ApplyBackgroundEffect(BackgroundEffectType.MicaAlt, 0.60);
        }
    }

    public void ApplyBackgroundEffect(BackgroundEffectType effect, double dimming = 0.60)
    {
        switch (effect)
        {
            case BackgroundEffectType.MicaAlt:
                this.SystemBackdrop = new MicaBackdrop
                {
                    Kind = MicaKind.BaseAlt
                };
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                ImageBackgroundGrid.Visibility = Visibility.Collapsed;
                break;

            case BackgroundEffectType.Mica:
                this.SystemBackdrop = new MicaBackdrop
                {
                    Kind = MicaKind.Base
                };
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                ImageBackgroundGrid.Visibility = Visibility.Collapsed;
                break;

            case BackgroundEffectType.LosSantosCinematic:
            case BackgroundEffectType.LosSantosSunset:
            case BackgroundEffectType.NeonNight:
            case BackgroundEffectType.VinewoodSkyline:
            case BackgroundEffectType.DelPerroTwilight:
            case BackgroundEffectType.CyberPulse:
                this.SystemBackdrop = null;
                MinimalBackgroundBorder.Visibility = Visibility.Collapsed;
                ImageBackgroundGrid.Visibility = Visibility.Visible;

                string fileName = effect switch
                {
                    BackgroundEffectType.LosSantosCinematic => "los_santos_cinematic.jpg",
                    BackgroundEffectType.LosSantosSunset => "los_santos_sunset.jpg",
                    BackgroundEffectType.NeonNight => "neon_night.jpg",
                    BackgroundEffectType.VinewoodSkyline => "vinewood_skyline.jpg",
                    BackgroundEffectType.DelPerroTwilight => "del_perro_twilight.jpg",
                    BackgroundEffectType.CyberPulse => "cyber_pulse.jpg",
                    _ => "los_santos_cinematic.jpg"
                };

                SetBackgroundImage(fileName, dimming);
                break;

            case BackgroundEffectType.Minimal:
            default:
                this.SystemBackdrop = null;
                MinimalBackgroundBorder.Visibility = Visibility.Visible;
                ImageBackgroundGrid.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private void SetBackgroundImage(string fileName, double dimming)
    {
        try
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "Assets", "Backgrounds", fileName);
            if (!File.Exists(filePath))
            {
                filePath = Path.Combine(AppContext.BaseDirectory, fileName);
            }

            if (File.Exists(filePath))
            {
                BackgroundImageControl.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(filePath));
            }
            else
            {
                BackgroundImageControl.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/Backgrounds/{fileName}"));
            }

            byte alpha = (byte)Math.Clamp((int)(dimming * 255), 25, 245);
            BackgroundScrimBorder.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(alpha, 10, 14, 23));
        }
        catch
        {
            // Ignore image load failure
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
