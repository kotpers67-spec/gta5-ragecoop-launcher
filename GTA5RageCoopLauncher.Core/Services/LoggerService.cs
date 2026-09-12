using System;
using System.Collections.ObjectModel;
using System.IO;

namespace GTA5RageCoopLauncher.Services;

public interface ILoggerService
{
    ObservableCollection<string> Logs { get; }
    event Action<string>? LogAdded;
    void Log(string message, string level = "INFO");
    void Clear();
    void SaveToFile(string path);
}

public class LoggerService : ILoggerService
{
    private readonly object _lock = new();
    public ObservableCollection<string> Logs { get; } = new();
    public event Action<string>? LogAdded;
    public static Action<Action>? UiDispatcher { get; set; }

    public void Log(string message, string level = "INFO")
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var entry = $"[{timestamp}] [{level}] {message}";

        void Append()
        {
            lock (_lock)
            {
                Logs.Add(entry);
                if (Logs.Count > 1000)
                {
                    Logs.RemoveAt(0);
                }
            }
            LogAdded?.Invoke(entry);
        }

        if (UiDispatcher != null)
        {
            UiDispatcher(Append);
        }
        else if (System.Threading.SynchronizationContext.Current != null)
        {
            System.Threading.SynchronizationContext.Current.Post(_ => Append(), null);
        }
        else
        {
            Append();
        }
    }

    public void Clear()
    {
        void DoClear()
        {
            lock (_lock)
            {
                Logs.Clear();
            }
        }

        if (UiDispatcher != null)
        {
            UiDispatcher(DoClear);
        }
        else
        {
            DoClear();
        }
    }

    public void SaveToFile(string path)
    {
        lock (_lock)
        {
            File.WriteAllLines(path, Logs);
        }
    }
}
