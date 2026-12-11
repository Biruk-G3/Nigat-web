using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nigat.Services;

public sealed record RemoteMacroInfo(string Id, string Label, string Category);

public sealed record RemoteStateSnapshot(
    string TrackTitle,
    string TrackArtist,
    bool IsPlaying,
    int VolumePercent,
    bool IsMuted,
    string ActiveTimerText,
    bool IsTimerRunning,
    bool IsPrivacyShieldActive,
    string TierLabel,
    IReadOnlyList<RemoteMacroInfo> Macros);

public sealed record RemoteActionRequest(string Action, string? Value = null, int? IntValue = null);

/// <summary>
/// Zero-admin-rights user-space TCP HTTP server exposing a mobile touch remote web app
/// over local Wi-Fi, secured by QR pairing token and rotating 6-digit PIN.
/// </summary>
public sealed class PhoneRemoteServer : IDisposable
{
    public const int DefaultPort = 48290;

    private readonly Func<RemoteStateSnapshot> _stateProvider;
    private readonly Func<RemoteActionRequest, RemoteStateSnapshot> _actionDispatcher;

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _failedPinAttempts;
    private DateTime _pinLockoutUntilUtc = DateTime.MinValue;
    private readonly object _sync = new();

    public bool IsRunning { get; private set; }
    public int Port { get; private set; } = DefaultPort;
    public string LocalIpAddress { get; private set; } = "127.0.0.1";
    public string PairingToken { get; private set; } = string.Empty;
    public string PairingPin { get; private set; } = string.Empty;
    public string LastActionSummary { get; private set; } = "Waiting for phone connection";
    public int RequestsServed { get; private set; }

    public string PairingUrl => $"http://{LocalIpAddress}:{Port}/?t={PairingToken}";
    public string ManualUrl => $"http://{LocalIpAddress}:{Port}";

    public event Action? StateChanged;

    public PhoneRemoteServer(
        Func<RemoteStateSnapshot> stateProvider,
        Func<RemoteActionRequest, RemoteStateSnapshot> actionDispatcher)
    {
        _stateProvider = stateProvider ?? throw new ArgumentNullException(nameof(stateProvider));
        _actionDispatcher = actionDispatcher ?? throw new ArgumentNullException(nameof(actionDispatcher));
        RotateCredentials();
    }

    public void RotateCredentials()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(12);
        PairingToken = Convert.ToHexString(bytes).ToLowerInvariant();
        int pin = RandomNumberGenerator.GetInt32(100000, 999999);
        PairingPin = pin.ToString();
        _failedPinAttempts = 0;
        _pinLockoutUntilUtc = DateTime.MinValue;
        StateChanged?.Invoke();
    }

    public bool Start(int preferredPort = DefaultPort)
    {
        lock (_sync)
        {
            if (IsRunning)
            {
                return true;
            }

            LocalIpAddress = DetectLanIpAddress();
            RotateCredentials();

            for (int attempt = 0; attempt < 5; attempt++)
            {
                int candidate = preferredPort + attempt;
                try
                {
                    var listener = new TcpListener(IPAddress.Any, candidate);
                    listener.Start();
                    _listener = listener;
                    Port = candidate;
                    IsRunning = true;
                    _cts = new CancellationTokenSource();
                    _ = Task.Run(() => AcceptLoopAsync(listener, _cts.Token));
                    LastActionSummary = $"Listening on {ManualUrl}";
                    StateChanged?.Invoke();
                    return true;
                }
                catch
                {
                    // Try next port if occupied
                }
            }

            LastActionSummary = "Unable to bind local Wi-Fi port.";
            StateChanged?.Invoke();
            return false;
        }
    }

    public void Stop()
    {
        lock (_sync)
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            try { _cts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            _cts?.Dispose();
            _cts = null;
            _listener = null;
            LastActionSummary = "Phone Remote stopped";
            StateChanged?.Invoke();
        }
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                TcpClient client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                _ = Task.Run(() => HandleClientAsync(client, ct), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                if (!IsRunning) break;
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 5000;

            using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);

            string? requestLine = await reader.ReadLineAsync(ct).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(requestLine))
            {
                return;
            }

            string[] parts = requestLine.Split(' ');
            if (parts.Length < 2)
            {
                await WriteResponseAsync(stream, 400, "text/plain", "Bad Request", ct).ConfigureAwait(false);
                return;
            }

            string method = parts[0].ToUpperInvariant();
            string rawTarget = parts[1];
            int contentLength = 0;
            string? headerToken = null;

            while (true)
            {
                string? line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                if (string.IsNullOrEmpty(line)) break;

                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string name = line[..colon].Trim();
                string value = line[(colon + 1)..].Trim();

                if (string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    int.TryParse(value, out contentLength);
                }
                else if (string.Equals(name, "X-Nigat-Token", StringComparison.OrdinalIgnoreCase))
                {
                    headerToken = value;
                }
            }

            string body = string.Empty;
            if (contentLength is > 0 and <= 32768)
            {
                char[] buf = new char[contentLength];
                int read = 0;
                while (read < contentLength)
                {
                    int n = await reader.ReadAsync(buf, read, contentLength - read).ConfigureAwait(false);
                    if (n <= 0) break;
                    read += n;
                }
                body = new string(buf, 0, read);
            }

            (string path, string? queryToken) = ParseTarget(rawTarget);
            string? providedToken = !string.IsNullOrWhiteSpace(headerToken) ? headerToken : queryToken;

            if (method == "GET" && path == "/")
            {
                await WriteResponseAsync(stream, 200, "text/html; charset=utf-8", MobileSpaHtml, ct).ConfigureAwait(false);
                return;
            }

            if (method == "POST" && path == "/api/pair")
            {
                if (DateTime.UtcNow < _pinLockoutUntilUtc)
                {
                    await WriteResponseAsync(stream, 429, "application/json", "{\"error\":\"Too many PIN attempts. Wait 30s.\"}", ct).ConfigureAwait(false);
                    return;
                }

                string? pin = TryReadJsonString(body, "pin");
                if (string.Equals(pin?.Trim(), PairingPin, StringComparison.Ordinal))
                {
                    _failedPinAttempts = 0;
                    RequestsServed++;
                    LastActionSummary = "Phone paired via PIN";
                    StateChanged?.Invoke();
                    string json = JsonSerializer.Serialize(new { token = PairingToken });
                    await WriteResponseAsync(stream, 200, "application/json", json, ct).ConfigureAwait(false);
                }
                else
                {
                    _failedPinAttempts++;
                    if (_failedPinAttempts >= 5)
                    {
                        _pinLockoutUntilUtc = DateTime.UtcNow.AddSeconds(30);
                    }
                    await WriteResponseAsync(stream, 401, "application/json", "{\"error\":\"Invalid pairing PIN\"}", ct).ConfigureAwait(false);
                }
                return;
            }

            if (!IsTokenValid(providedToken))
            {
                await WriteResponseAsync(stream, 401, "application/json", "{\"error\":\"Unauthorized\"}", ct).ConfigureAwait(false);
                return;
            }

            if (method == "GET" && path == "/api/state")
            {
                RemoteStateSnapshot snap = _stateProvider();
                string json = JsonSerializer.Serialize(snap, JsonOptions);
                await WriteResponseAsync(stream, 200, "application/json", json, ct).ConfigureAwait(false);
                return;
            }

            if (method == "POST" && path == "/api/action")
            {
                RemoteActionRequest? req = JsonSerializer.Deserialize<RemoteActionRequest>(body, JsonOptions);
                if (req is null || string.IsNullOrWhiteSpace(req.Action))
                {
                    await WriteResponseAsync(stream, 400, "application/json", "{\"error\":\"Missing action\"}", ct).ConfigureAwait(false);
                    return;
                }

                RemoteStateSnapshot updated = _actionDispatcher(req);
                RequestsServed++;
                LastActionSummary = $"Phone: {req.Action} ({DateTime.Now:HH:mm:ss})";
                StateChanged?.Invoke();
                string json = JsonSerializer.Serialize(updated, JsonOptions);
                await WriteResponseAsync(stream, 200, "application/json", json, ct).ConfigureAwait(false);
                return;
            }

            await WriteResponseAsync(stream, 404, "application/json", "{\"error\":\"Not found\"}", ct).ConfigureAwait(false);
        }
    }

    private bool IsTokenValid(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(PairingToken))
        {
            return false;
        }
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(token.Trim()),
            Encoding.UTF8.GetBytes(PairingToken));
    }

    private static (string Path, string? Token) ParseTarget(string raw)
    {
        int q = raw.IndexOf('?');
        string path = q >= 0 ? raw[..q] : raw;
        string? token = null;
        if (q >= 0 && q + 1 < raw.Length)
        {
            foreach (string pair in raw[(q + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0 && string.Equals(pair[..eq], "t", StringComparison.OrdinalIgnoreCase))
                {
                    token = Uri.UnescapeDataString(pair[(eq + 1)..]);
                }
            }
        }
        return (path, token);
    }

    private static string? TryReadJsonString(string json, string propName)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty(propName, out JsonElement val))
            {
                return val.GetString();
            }
        }
        catch
        {
        }
        return null;
    }

    private static async Task WriteResponseAsync(
        NetworkStream stream,
        int statusCode,
        string contentType,
        string body,
        CancellationToken ct)
    {
        byte[] payload = Encoding.UTF8.GetBytes(body);
        string statusText = statusCode switch
        {
            200 => "OK",
            400 => "Bad Request",
            401 => "Unauthorized",
            404 => "Not Found",
            429 => "Too Many Requests",
            _ => "Error"
        };

        string headers =
            $"HTTP/1.1 {statusCode} {statusText}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {payload.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n";

        byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
        await stream.WriteAsync(headerBytes, ct).ConfigureAwait(false);
        await stream.WriteAsync(payload, ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    private static string DetectLanIpAddress()
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                foreach (UnicastIPAddressInformation addr in ni.GetIPProperties().UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                        !IPAddress.IsLoopback(addr.Address))
                    {
                        string ip = addr.Address.ToString();
                        if (ip.StartsWith("192.168.", StringComparison.Ordinal) ||
                            ip.StartsWith("10.", StringComparison.Ordinal) ||
                            ip.StartsWith("172.", StringComparison.Ordinal))
                        {
                            return ip;
                        }
                    }
                }
            }
        }
        catch
        {
        }
        return "127.0.0.1";
    }

    public void Dispose() => Stop();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private const string MobileSpaHtml = """
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no" />
<title>Nigat Phone Remote</title>
<style>
  :root { --bg:#0b0c0e; --card:#14161b; --gold:#ffb020; --green:#1fa45b; --red:#e5484d; --text:#f5f5f7; --muted:#8e8e93; }
  * { box-sizing:border-box; -webkit-tap-highlight-color:transparent; }
  body { margin:0; background:var(--bg); color:var(--text); font-family:system-ui,-apple-system,sans-serif; padding-bottom:84px; }
  header { position:sticky; top:0; z-index:20; height:52px; padding:0 16px; background:rgba(11,12,14,.9); backdrop-filter:blur(10px); border-bottom:1px solid rgba(255,255,255,.08); display:flex; align-items:center; justify-content:space-between; }
  .brand { font-weight:700; font-size:15px; display:flex; align-items:center; gap:8px; }
  .dot { width:8px; height:8px; border-radius:99px; background:var(--green); }
  main { padding:16px; max-width:560px; margin:0 auto; display:grid; gap:14px; }
  .card { background:var(--card); border:1px solid rgba(255,255,255,.09); border-radius:18px; padding:16px; }
  .muted { color:var(--muted); font-size:12px; }
  .title { font-weight:600; font-size:15px; margin:4px 0 12px; }
  .row { display:flex; gap:10px; align-items:center; justify-content:space-between; }
  button { min-height:48px; min-width:48px; border-radius:14px; border:1px solid rgba(255,255,255,.12); background:#1c1f26; color:var(--text); font-size:14px; font-weight:600; cursor:pointer; flex:1; }
  button:active { transform:scale(.97); }
  .primary { background:var(--gold); color:#000; border-color:var(--gold); }
  .danger { background:rgba(229,72,77,.15); color:var(--red); border-color:rgba(229,72,77,.4); }
  .shield-on { background:var(--red); color:#fff; border-color:var(--red); }
  input[type=range] { width:100%; accent-color:var(--gold); height:32px; }
  textarea, input[type=text] { width:100%; background:#0b0c0e; color:var(--text); border:1px solid rgba(255,255,255,.15); border-radius:12px; padding:12px; font-size:14px; }
  nav { position:fixed; bottom:0; left:0; right:0; height:68px; background:rgba(17,19,23,.95); backdrop-filter:blur(12px); border-top:1px solid rgba(255,255,255,.08); display:grid; grid-template-columns:repeat(4,1fr); padding:6px 8px; gap:6px; }
  nav button { min-height:44px; background:transparent; border:none; font-size:11px; color:var(--muted); display:flex; flex-direction:column; align-items:center; justify-content:center; }
  nav button.active { color:var(--gold); }
  .hide { display:none !important; }
  .big-timer { font-family:ui-monospace,monospace; font-size:38px; font-weight:700; text-align:center; margin:8px 0 16px; color:var(--gold); }
</style>
</head>
<body>
<header>
  <div class="brand"><span class="dot"></span> Nigat Remote</div>
  <span id="tierBadge" class="muted">Connecting…</span>
</header>

<main id="pinScreen" class="hide">
  <div class="card">
    <div class="muted">PAIR WITH DESKTOP</div>
    <div class="title">Enter 6-Digit PIN shown in Nigat</div>
    <input id="pinInput" type="text" inputmode="numeric" maxlength="6" placeholder="123456" style="text-align:center;font-size:22px;letter-spacing:6px;margin-bottom:12px;" />
    <button class="primary" onclick="pairPin()">Connect to PC</button>
    <p id="pinErr" class="muted" style="color:var(--red);margin-top:8px;"></p>
  </div>
</main>

<main id="appMain" class="hide">
  <section id="tab-controls" class="card">
    <div class="muted">NOW PLAYING</div>
    <div id="trackTitle" class="title">No active media</div>
    <div class="row" style="margin-bottom:14px;">
      <button onclick="act('media_prev')">⏮ Prev</button>
      <button id="playBtn" class="primary" onclick="act('media_play_pause')">⏯ Play / Pause</button>
      <button onclick="act('media_next')">Next ⏭</button>
    </div>
    <div class="row"><span class="muted">SYSTEM VOLUME</span><span id="volTxt" class="muted">50%</span></div>
    <input id="volRange" type="range" min="0" max="100" value="50" onchange="act('volume_set', null, Number(this.value))" />
    <div class="row" style="margin-top:10px;">
      <button onclick="act('volume_mute')">🔇 Toggle Mute</button>
      <button id="shieldBtn" onclick="act('privacy_toggle')">🛡 Privacy Shield</button>
    </div>
  </section>

  <section id="tab-timers" class="card hide">
    <div class="muted">POMODORO &amp; FOCUS</div>
    <div id="timerReadout" class="big-timer">25:00</div>
    <div class="row">
      <button class="primary" onclick="act('timer_start')">▶ Start</button>
      <button onclick="act('timer_pause')">⏸ Pause</button>
      <button onclick="act('timer_reset')">↺ Reset</button>
    </div>
  </section>

  <section id="tab-send" class="card hide">
    <div class="muted">SEND TO PC</div>
    <div class="title">Quick Note or Clipboard Push</div>
    <textarea id="sendBox" rows="4" placeholder="Type snippet, link, or Amharic/English note..."></textarea>
    <div class="row" style="margin-top:12px;">
      <button class="primary" onclick="sendText('note_append')">Save to Notes</button>
      <button onclick="sendText('clipboard_send')">Copy to PC Clipboard</button>
    </div>
  </section>

  <section id="tab-macros" class="card hide">
    <div class="muted">DEV MACROS</div>
    <div class="title">One-Tap Workspace Triggers</div>
    <div id="macrosList" style="display:grid;gap:10px;"></div>
  </section>
</main>

<nav id="bottomNav" class="hide">
  <button class="active" onclick="showTab('controls',this)">Controls</button>
  <button onclick="showTab('timers',this)">Timers</button>
  <button onclick="showTab('send',this)">Send</button>
  <button onclick="showTab('macros',this)">Macros</button>
</nav>

<script>
const params = new URLSearchParams(location.search);
let token = params.get('t') || sessionStorage.getItem('nigat_remote_token') || '';
if (token) sessionStorage.setItem('nigat_remote_token', token);

function showTab(id, btn) {
  ['controls','timers','send','macros'].forEach(t => document.getElementById('tab-'+t).classList.toggle('hide', t !== id));
  document.querySelectorAll('nav button').forEach(b => b.classList.remove('active'));
  if (btn) btn.classList.add('active');
}

async function pairPin() {
  const pin = document.getElementById('pinInput').value.trim();
  const res = await fetch('/api/pair', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({pin}) });
  const data = await res.json();
  if (!res.ok) { document.getElementById('pinErr').textContent = data.error || 'Failed'; return; }
  token = data.token;
  sessionStorage.setItem('nigat_remote_token', token);
  boot();
}

async function act(action, value = null, intValue = null) {
  const res = await fetch('/api/action', {
    method:'POST',
    headers:{'Content-Type':'application/json','X-Nigat-Token':token},
    body:JSON.stringify({action, value, intValue})
  });
  if (res.status === 401) return showPin();
  applyState(await res.json());
}

function sendText(action) {
  const box = document.getElementById('sendBox');
  if (!box.value.trim()) return;
  act(action, box.value.trim());
  box.value = '';
}

function applyState(s) {
  document.getElementById('tierBadge').textContent = s.tierLabel || 'Connected';
  document.getElementById('trackTitle').textContent = s.trackTitle ? (s.trackTitle + (s.trackArtist ? ' · ' + s.trackArtist : '')) : 'No active media';
  document.getElementById('playBtn').textContent = s.isPlaying ? '⏸ Pause' : '▶ Play';
  document.getElementById('volTxt').textContent = s.isMuted ? 'Muted' : (s.volumePercent + '%');
  document.getElementById('volRange').value = s.volumePercent;
  document.getElementById('timerReadout').textContent = s.activeTimerText || '25:00';
  const shield = document.getElementById('shieldBtn');
  shield.textContent = s.isPrivacyShieldActive ? '🛡 Shield ON' : '🛡 Privacy Shield';
  shield.classList.toggle('shield-on', !!s.isPrivacyShieldActive);
  const ml = document.getElementById('macrosList');
  ml.innerHTML = '';
  (s.macros || []).forEach(m => {
    const b = document.createElement('button');
    b.textContent = m.label;
    b.onclick = () => act('macro_run', m.id);
    ml.appendChild(b);
  });
}

function showPin() {
  document.getElementById('pinScreen').classList.remove('hide');
  document.getElementById('appMain').classList.add('hide');
  document.getElementById('bottomNav').classList.add('hide');
}

async function poll() {
  if (!token) return showPin();
  try {
    const res = await fetch('/api/state', { headers:{'X-Nigat-Token':token} });
    if (res.status === 401) return showPin();
    applyState(await res.json());
  } catch {}
}

function boot() {
  if (!token) return showPin();
  document.getElementById('pinScreen').classList.add('hide');
  document.getElementById('appMain').classList.remove('hide');
  document.getElementById('bottomNav').classList.remove('hide');
  poll();
}

boot();
setInterval(poll, 1400);
</script>
</body>
</html>
""";
}
