using System;
using System.IO;
using System.Threading;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace GTA5RageCoopLauncher;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "startup.log");
        try
        {
            File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] Program.Main entered\n");

            ComWrappersSupport.InitializeComWrappers();
            File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] ComWrappersSupport initialized\n");

            Application.Start((p) =>
            {
                try
                {
                    File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] Application.Start callback\n");
                    var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
                    SynchronizationContext.SetSynchronizationContext(context);
                    new App();
                }
                catch (Exception exInStart)
                {
                    File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] EXCEPTION IN APPLICATION.START: {exInStart}\n");
                    throw;
                }
            });
        }
        catch (Exception ex)
        {
            File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss.fff}] FATAL EXCEPTION IN MAIN: {ex}\n");
        }
    }
}
