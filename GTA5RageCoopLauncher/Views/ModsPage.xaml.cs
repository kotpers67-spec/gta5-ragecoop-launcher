using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GTA5RageCoopLauncher.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace GTA5RageCoopLauncher.Views;

public sealed partial class ModsPage : Page
{
    public ModsViewModel ViewModel => ((App)Application.Current).MainVm.ModsVm;

    public ModsPage()
    {
        this.InitializeComponent();
    }

    private void OpenDownload_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string url && !string.IsNullOrEmpty(url))
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch { }
        }
    }

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = DataPackageOperation.Copy;
        e.DragUIOverride.Caption = "Установить ZIP архив";
    }

    private async void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            var items = await e.DataView.GetStorageItemsAsync();
            foreach (var item in items)
            {
                if (item.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ViewModel.HandleDroppedFile(item.Path);
                }
            }
        }
    }
}
