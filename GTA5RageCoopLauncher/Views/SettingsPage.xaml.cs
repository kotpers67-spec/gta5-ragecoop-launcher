using GTA5RageCoopLauncher.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel => ((App)Application.Current).MainVm.SettingsVm;

    public SettingsPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) => { App.Telemetry.PreferenceChanged += RefreshTelemetry; RefreshTelemetry(); };
        Unloaded += (_, _) => App.Telemetry.PreferenceChanged -= RefreshTelemetry;
    }
    private bool syncingTelemetry;
    private void RefreshTelemetry(){syncingTelemetry=true;try{var t=App.Telemetry;TelemetryToggle.IsEnabled=t.Configured;TelemetryToggle.IsOn=t.Enabled;TelemetryDestination.Text="Получатель: "+t.Destination;TelemetryStatus.Text=t.LastPreferenceSaved?"Отключение прекращает отправку и удаляет ID.":"Не удалось сохранить выбор. Отправка остановлена.";}finally{syncingTelemetry=false;}}
    private void TelemetryToggle_Toggled(object sender,RoutedEventArgs e){if(!syncingTelemetry && TelemetryToggle!=null)App.Telemetry.SetEnabled(TelemetryToggle.IsOn);}
}