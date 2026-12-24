using System;
using System.IO;
using GTA5RageCoopLauncher.ViewModels;
using GTA5RageCoopLauncher.Services;
using Microsoft.UI.Xaml;

namespace GTA5RageCoopLauncher;

public partial class App : Application
{
    public static DiagnosticTelemetry Telemetry { get; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GTA5RageCoopLauncher", "diagnostic_telemetry_consent.json"),
        Environment.GetEnvironmentVariable("HDB_TELEMETRY_ENDPOINT") ?? "https://hdb-telemetry.kotpers67.workers.dev/v1/events",
        System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "2.1.1");
    public static Window Window { get; private set; } = null!;
    public static MainWindow MainWindowInstance => (MainWindow)Window;
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;
    public static nint WindowHandle => WinRT.Interop.WindowNative.GetWindowHandle(Window);

    public new static App Current => (App)Application.Current;
    public MainViewModel MainVm { get; private set; } = null!;

    public App()
    {
        AppDomain.CurrentDomain.FirstChanceException += (s, e) =>
        {
            LogCrash("FirstChance", e.Exception?.ToString());
        };

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            LogCrash("AppDomain", e.ExceptionObject?.ToString()); Telemetry.Error();
        };

        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            LogCrash("TaskScheduler", e.Exception?.ToString()); Telemetry.Error();
            e.SetObserved();
        };

        UnhandledException += (sender, e) =>
        {
            LogCrash("WinUI.UnhandledException", $"Message: {e.Message}\nException: {e.Exception}\nStackTrace:\n{e.Exception?.StackTrace}");
            Telemetry.Error(); e.Handled = true;
        };

        AppDomain.CurrentDomain.ProcessExit += (_, _) => Telemetry.Dispose();
        InitializeComponent();
    }

    private static void LogCrash(string source, string? details)
    {
        var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}]\n{details}\n-----------------------------------\n";
        try
        {
            File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), text);
        }
        catch { }
        try
        {
            var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            File.AppendAllText(Path.Combine(desktopDir, "ragecoop_crash.log"), text);
        }
        catch { }
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        try
        {
            DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            GTA5RageCoopLauncher.Services.LoggerService.UiDispatcher = action => DispatcherQueue?.TryEnqueue(() => action());

            MainVm = new MainViewModel();
            Window = new MainWindow();
            Window.Activate(); Telemetry.Start();

            // Register ragecoop:// protocol in Windows Registry (HKCU)
            try
            {
                var exePath = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GTA5RageCoopLauncher.exe");
                MainVm.ProtocolService.RegisterRageCoopProtocol(exePath);
            }
            catch (Exception ex)
            {
                MainVm.Logger.Log($"Ошибка регистрации протокола: {ex.Message}", "WARN");
            }

            // Check for protocol activation args
            CheckForProtocolActivation();
        }
        catch (Exception ex)
        {
            var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.WriteAllText(logPath, $"[ONLAUNCHED CRASH]\n{ex}");
            throw;
        }
    }

    private void CheckForProtocolActivation()
    {
        try
        {
            var cmdArgs = Environment.GetCommandLineArgs();
            foreach (var a in cmdArgs)
            {
                if (a.Contains("ragecoop://", StringComparison.OrdinalIgnoreCase))
                {
                    var clean = a.Trim().Trim('"', '\'');
                    var idx = clean.IndexOf("ragecoop://", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        var uri = clean.Substring(idx);
                        var info = MainVm.ProtocolService.ParseDeepLink(uri);
                        if (info != null)
                        {
                            DispatcherQueue.TryEnqueue(async () =>
                            {
                                await System.Threading.Tasks.Task.Delay(600);
                                await MainWindowInstance.ShowFriendConnectDialogAsync(info);
                            });
                            break;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MainVm.Logger.Log($"Ошибка обработки аргументов протокола: {ex.Message}", "WARN");
        }
    }
}
