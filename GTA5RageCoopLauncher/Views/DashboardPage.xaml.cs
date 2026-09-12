using GTA5RageCoopLauncher.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class DashboardPage : Page
{
    public HostViewModel HostVm => ((App)Application.Current).MainVm.HostVm;
    public PlayerViewModel PlayerVm => ((App)Application.Current).MainVm.PlayerVm;

    public DashboardPage()
    {
        this.InitializeComponent();
    }
}
