using System;
using GTA5RageCoopLauncher.ViewModels;
using GTA5RageCoopLauncher.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GTA5RageCoopLauncher;

public sealed partial class MainPage : Page
{
    public MainViewModel ViewModel => ((App)Application.Current).MainVm;

    public MainPage()
    {
        this.InitializeComponent();

        if (ViewModel.IsTabsVisible)
        {
            HostTabFrame.Navigate(typeof(HostPage));
            PlayerTabFrame.Navigate(typeof(PlayerPage));
            ModsTabFrame.Navigate(typeof(ModsPage));
            LogsTabFrame.Navigate(typeof(LogsPage));
            SettingsTabFrame.Navigate(typeof(SettingsPage));
        }
        else if (ViewModel.IsDashboardVisible)
        {
            DashboardFrame.Navigate(typeof(DashboardPage));
        }
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        if (NavView.MenuItems.Count > 0 && ContentFrame.Content == null)
        {
            NavView.SelectedItem = NavView.MenuItems[0];
            ContentFrame.Navigate(typeof(HostPage));
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            ContentFrame.Navigate(typeof(SettingsPage));
            return;
        }

        if (args.SelectedItem is NavigationViewItem item)
        {
            var tag = item.Tag?.ToString();
            Type pageType = tag switch
            {
                "Host" => typeof(HostPage),
                "Player" => typeof(PlayerPage),
                "Dashboard" => typeof(DashboardPage),
                "Mods" => typeof(ModsPage),
                "Logs" => typeof(LogsPage),
                _ => typeof(HostPage)
            };
            ContentFrame.Navigate(pageType);
        }
    }

    private void OpenModsFromDashboard_Click(object sender, RoutedEventArgs e)
    {
        DashboardFrame.Navigate(typeof(ModsPage));
    }

    private void OpenLogsFromDashboard_Click(object sender, RoutedEventArgs e)
    {
        DashboardFrame.Navigate(typeof(LogsPage));
    }

    private void OpenSettingsFromDashboard_Click(object sender, RoutedEventArgs e)
    {
        DashboardFrame.Navigate(typeof(SettingsPage));
    }
}
