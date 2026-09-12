using System;
using System.Diagnostics;
using System.IO;

namespace GTA5RageCoopLauncher.Services;

public interface IServerService
{
    bool IsRunning { get; }
    event Action<string>? ServerOutput;
    event Action<bool>? ServerStateChanged;
    bool StartServer(string appRoot, string serverExeRelOrAbs, out string error);
    void StopServer();
}

public class ServerService : IServerService
{
    private Process? _serverProcess;
    public bool IsRunning => _serverProcess != null && !_serverProcess.HasExited;

    public event Action<string>? ServerOutput;
    public event Action<bool>? ServerStateChanged;

    public bool StartServer(string appRoot, string serverExeRelOrAbs, out string error)
    {
        error = string.Empty;
        StopServer();

        var fullPath = Path.IsPathRooted(serverExeRelOrAbs)
            ? serverExeRelOrAbs
            : Path.Combine(appRoot, serverExeRelOrAbs);

        if (!File.Exists(fullPath))
        {
            error = $"Сервер не найден по пути: {fullPath}. Убедитесь, что RageCoop.Server.exe распакован в папку server.";
            return false;
        }

        try
        {
            var workingDir = Path.GetDirectoryName(fullPath) ?? appRoot;
            var psi = new ProcessStartInfo
            {
                FileName = fullPath,
                WorkingDirectory = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            _serverProcess = new Process { StartInfo = psi };
            _serverProcess.EnableRaisingEvents = true;

            _serverProcess.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data)) ServerOutput?.Invoke(e.Data);
            };
            _serverProcess.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data)) ServerOutput?.Invoke($"[ERR] {e.Data}");
            };
            _serverProcess.Exited += (_, _) =>
            {
                ServerStateChanged?.Invoke(false);
            };

            _serverProcess.Start();
            _serverProcess.BeginOutputReadLine();
            _serverProcess.BeginErrorReadLine();

            ServerStateChanged?.Invoke(true);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Не удалось запустить сервер: {ex.Message}";
            return false;
        }
    }

    public void StopServer()
    {
        if (_serverProcess != null)
        {
            try
            {
                if (!_serverProcess.HasExited)
                {
                    _serverProcess.Kill(true);
                    _serverProcess.WaitForExit(3000);
                }
            }
            catch { }
            finally
            {
                _serverProcess.Dispose();
                _serverProcess = null;
                ServerStateChanged?.Invoke(false);
            }
        }
    }
}
