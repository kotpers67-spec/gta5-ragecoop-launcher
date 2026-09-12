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
    }
}
