using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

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
            var iconPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (System.IO.File.Exists(iconPath))
            {
                AppWindow.SetIcon(iconPath);
            }
        }
        catch
        {
            // Ignore icon setting failures on custom platforms
        }

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(MainPage));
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
        catch (System.Exception ex)
        {
            App.Current.MainVm.Logger.Log($"Ошибка отображения диалога подключения: {ex.Message}", "ERROR");
        }
    }
}
