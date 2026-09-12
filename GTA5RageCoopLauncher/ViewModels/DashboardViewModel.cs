using CommunityToolkit.Mvvm.ComponentModel;

namespace GTA5RageCoopLauncher.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    public HostViewModel HostVm { get; }
    public PlayerViewModel PlayerVm { get; }

    public DashboardViewModel(HostViewModel hostVm, PlayerViewModel playerVm)
    {
        HostVm = hostVm;
        PlayerVm = playerVm;
    }
}
