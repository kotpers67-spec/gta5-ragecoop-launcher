using GTA5RageCoopLauncher.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class LogsPage : Page
{
    public LogsViewModel ViewModel => ((App)App.Current).MainVm.LogsVm;

    public LogsPage()
    {
        this.InitializeComponent();
    }
}
