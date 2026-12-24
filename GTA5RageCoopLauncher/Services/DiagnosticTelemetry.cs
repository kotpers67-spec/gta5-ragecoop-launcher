using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace GTA5RageCoopLauncher.Services;

// No application data, exception text, hardware IDs or addresses may enter this service.
public enum TelemetryDecision { Unknown, Accepted, Declined }

public sealed class DiagnosticTelemetry : IDisposable
{
    private sealed record Consent(string Endpoint, Guid? Installation, string? Decision = null);
    private TelemetryDecision _decision = TelemetryDecision.Unknown;
    private readonly object _gate = new();
    private readonly string _consentPath;
    private readonly Uri? _endpoint;
    private readonly string _version;
    private readonly HttpClient _http;
    private Consent? _consent;
    private CancellationTokenSource? _active;
    private Timer? _timer;
    private bool _started;
    private bool _disposed;
    private DateTimeOffset _lastError = DateTimeOffset.MinValue;
    public string Destination => _endpoint?.AbsoluteUri ?? "";
    public bool Configured => _endpoint != null;
    public bool Enabled { get { lock (_gate) return _consent != null; } }
    public TelemetryDecision Decision { get { lock (_gate) return _decision; } }
    public event Action? PreferenceChanged;
    public bool LastPreferenceSaved { get; private set; } = true;

    public DiagnosticTelemetry(string consentPath, string? endpoint, string version, HttpMessageHandler? testHandler = null)
    {
        _consentPath = consentPath;
        _version = version;
        if (version.Length <= 40 && Regex.IsMatch(version, @"^v?[0-9]+(?:\.[0-9]+){0,3}(?:[-+][A-Za-z0-9.-]+)?$") &&
            Uri.TryCreate(endpoint, UriKind.Absolute, out var u) &&
            u.Scheme == "https" && u.UserInfo == "" && u.Query == "" && u.Fragment == "" && u.AbsolutePath == "/v1/events")
        {
            _endpoint = u;
            try
            {
                var old = JsonSerializer.Deserialize<Consent>(File.ReadAllText(consentPath));
                if (old != null && old.Endpoint == u.AbsoluteUri)
                {
                    if (old.Decision == "declined")
                    {
                        _decision = TelemetryDecision.Declined;
                        LastPreferenceSaved = Save(new Consent(u.AbsoluteUri, null, "declined"));
                    }
                    else if ((old.Decision == null || old.Decision == "accepted") &&
                            old.Installation is Guid id && IsUuid4(id))
                    {
                        var candidate = new Consent(u.AbsoluteUri, id, "accepted");
                        LastPreferenceSaved = Save(candidate);
                        if (LastPreferenceSaved) { _consent = candidate; _decision = TelemetryDecision.Accepted; }
                    }
                }
            }
            catch { /* Missing/unreadable config means off. */ }
        }
        _http = new HttpClient(testHandler ?? new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseDefaultCredentials = false
        }) { Timeout = TimeSpan.FromSeconds(5) };
    }

    private static bool IsUuid4(Guid id) =>
        Regex.IsMatch(id.ToString("D"), @"^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$");

    private bool Save(Consent value)
    {
        string temp = _consentPath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_consentPath)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(value, new JsonSerializerOptions
            { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }));
            File.Move(temp, _consentPath, true);
            return true;
        }
        catch { return false; }
        finally { try { File.Delete(temp); } catch { } }
    }

    public bool SetEnabled(bool value)
    {
        bool result = SetEnabledCore(value);
        try { PreferenceChanged?.Invoke(); } catch { /* UI preference notification only */ }
        return result;
    }

    private bool SetEnabledCore(bool value)
    {
        lock (_gate)
        {
            if (_disposed) return false;
            if (!value)
            {
                _consent = null;
                _started = false;
                _active?.Cancel();
                _active = null;
                _decision = TelemetryDecision.Declined;
                LastPreferenceSaved = _endpoint != null && Save(new Consent(_endpoint.AbsoluteUri, null, "declined"));
                if (!LastPreferenceSaved) { try { File.Delete(_consentPath); } catch { } }
                return false;
            }
            if (_endpoint == null) return false;
            if (_consent != null) return true;
            var next = new Consent(_endpoint.AbsoluteUri, Guid.NewGuid(), "accepted");
            LastPreferenceSaved = Save(next);
            if (!LastPreferenceSaved) return false;
            _consent = next;
            _decision = TelemetryDecision.Accepted;
            _started = true;
            Emit("startup");
            return true;
        }
    }

    // Call once after the main window launches.
    public void Start()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _timer ??= new Timer(_ => Emit("heartbeat"), null, TimeSpan.FromHours(6), TimeSpan.FromHours(6));
            if (!_started && _consent != null) { _started = true; Emit("startup"); }
        }
    }

    public void Error() => Emit("error");

    private void Emit(string kind)
    {
        lock (_gate)
        {
            if (_disposed || _endpoint == null || _consent == null || _active != null) return;
            if (kind == "error")
            {
                if (DateTimeOffset.UtcNow - _lastError < TimeSpan.FromMinutes(1)) return;
                _lastError = DateTimeOffset.UtcNow;
            }
            var cancel = new CancellationTokenSource();
            _active = cancel;
            var payload = new System.Collections.Generic.Dictionary<string, object>
            {
                ["project"] = "gta5-ragecoop-launcher", ["version"] = _version,
                ["install_id"] = _consent.Installation!.Value.ToString("D"), ["event"] = kind,
                ["consent"] = true, ["os"] = "windows"
            };
            if (kind == "error") payload["error_code"] = "UNHANDLED_EXCEPTION";
            // Best-effort asynchronous one-request bound, no network queue, no retry.
            _ = SendAsync(payload, cancel);
        }
    }

    private async Task SendAsync(System.Collections.Generic.Dictionary<string, object> payload, CancellationTokenSource cancel)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(_endpoint!, payload, cancel.Token).ConfigureAwait(false);
        }
        catch { /* Diagnostics must never interrupt user workflow. */ }
        finally
        {
            lock (_gate) { if (ReferenceEquals(_active, cancel)) _active = null; }
            cancel.Dispose();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _active?.Cancel();
            _active = null;
            _timer?.Dispose();
            _http.Dispose();
        }
    }
}
