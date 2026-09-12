using System;
using GTA5RageCoopLauncher.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class PlayerPage : Page
{
    public PlayerViewModel ViewModel => ((App)Application.Current).MainVm.PlayerVm;

    public PlayerPage()
    {
        this.InitializeComponent();
    }

    private async void BrowseGameFolder_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        picker.SuggestedStartLocation = PickerLocationId.ComputerFolder;
        picker.FileTypeFilter.Add("*");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var folder = await picker.PickSingleFolderAsync();
        if (folder != null)
        {
            ViewModel.SetGamePath(folder.Path);
        }
    }
}
