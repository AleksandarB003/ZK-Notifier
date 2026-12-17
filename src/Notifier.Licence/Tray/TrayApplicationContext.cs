using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using Microsoft.Win32;
using Notifier.Licence.Api;
using Notifier.Licence.Logic;
using Notifier.Licence.Models;
using Notifier.Licence.Settings;

namespace Notifier.Licence.Tray;

/// <summary>
/// Srce Licence Notifier aplikacije: tray ikonica, meni, polling loop,
/// detekcija novih licenci, notifikacije, podešavanja i ponašanje na greške.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private const string AppTitle = "Licence Notifier";
    private const int MaxItemIds = 10_000;

    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _countItem;
    private readonly ToolStripMenuItem _statusItem;
    private readonly HttpClient _httpClient;
    private readonly NotificationApiClient _api;
    private readonly SettingsStore _settingsStore;
    private readonly ChangeDetector _detector = new();
    private readonly DateRolloverWatcher _rollover;
    private readonly SynchronizationContext _uiContext;
    private readonly SemaphoreSlim _pollLock = new(1, 1);
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly object _delayLock = new();
    private readonly Task _loopTask;

    private volatile AppSettings _settings;
    private volatile bool _wakeRequested;
    private Icon? _currentIcon;
    private CancellationTokenSource? _delayCts;
    private int? _lastCount;
    private string _lastTargetUrl = string.Empty;
    private int _consecutiveFailures;
    private int? _shownIconCount;
    private bool _shownIconIsError;
    private bool _iconInitialized;
    private bool _exiting;
    private bool _disposed;

    public TrayApplicationContext()
    {
        _settingsStore = new SettingsStore(SettingsStore.DefaultPath);
        var loaded = _settingsStore.Load();
        _settings = SettingsStore.TryValidate(loaded, out _)
            ? SettingsStore.Normalize(loaded)
            : new AppSettings();

        // Uskladi Windows auto-start sa sačuvanim podešavanjem (npr. ako se exe pomerio).
        try
        {
            AutoStartManager.SetEnabled(_settings.StartWithWindows);
        }
        catch
        {
            // registry nije kritičan za rad aplikacije
        }

        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _api = new NotificationApiClient(_httpClient);
        _rollover = new DateRolloverWatcher(() => DateTimeOffset.Now);

        _icon = new NotifyIcon { Visible = true, Text = AppTitle };
        UpdateIcon(null, false);

        _countItem = new ToolStripMenuItem("Broj licenci: -") { Enabled = false };
        _statusItem = new ToolStripMenuItem("Provera nije izvršena") { Enabled = false };

        var refreshItem = new ToolStripMenuItem("Osveži sada");
        refreshItem.Click += async (_, _) => await RefreshNowAsync();

        var openItem = new ToolStripMenuItem("Otvori stranicu licenci");
        openItem.Click += (_, _) => OpenUrl(_lastTargetUrl);

        var settingsItem = new ToolStripMenuItem("Podešavanja...");
        settingsItem.Click += (_, _) => OpenSettings();

        var exitItem = new ToolStripMenuItem("Izlaz");
        exitItem.Click += (_, _) => ExitApplication();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _countItem,
            _statusItem,
            new ToolStripSeparator(),
            refreshItem,
            openItem,
            settingsItem,
            new ToolStripSeparator(),
            exitItem
        });

        _icon.ContextMenuStrip = _menu;
        _icon.BalloonTipClicked += (_, _) => OpenUrl(_lastTargetUrl);
        _icon.DoubleClick += (_, _) => OpenUrl(_lastTargetUrl);

        // Posle sleep/resume i vraćanja mreže ne čekamo interval, odmah proveravamo.
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;

        _loopTask = Task.Run(() => PollingLoopAsync(_lifetimeCts.Token));
    }

    // ---------- Polling ----------

    private async Task PollingLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            _wakeRequested = false;
            PollResult? result = null;

            try
            {
                result = await RefreshAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                // RefreshAsync već hvata greške; ovo je samo zaštita za loop.
            }

            if (result is not null)
            {
                if (result.IsSuccess)
                    _consecutiveFailures = 0;
                else
                    _consecutiveFailures = Math.Min(_consecutiveFailures + 1, 3);
            }

            if (token.IsCancellationRequested)
                break;

            if (_wakeRequested)
                continue; // zahtev za trenutnu proveru je stigao dok je provera bila u toku

            var delay = ComputeDelay();
            var delayCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            lock (_delayLock)
                _delayCts = delayCts;

            try
            {
                await Task.Delay(delay, delayCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                // podešavanja / resume / mreža → odmah nova provera
            }
            catch (OperationCanceledException)
            {
                // zaustavljanje
            }
            finally
            {
                lock (_delayLock)
                {
                    if (ReferenceEquals(_delayCts, delayCts))
                        _delayCts = null;
                }
                delayCts.Dispose();
            }
        }
    }

    /// <summary>
    /// Interval iz podešavanja, sa backoff-om kad server nije dostupan i ±10% jitter-a.
    /// </summary>
    private TimeSpan ComputeDelay()
    {
        var baseInterval = Math.Clamp(
            _settings.IntervalSeconds,
            SettingsStore.MinIntervalSeconds,
            SettingsStore.MaxIntervalSeconds);

        var backoffFactor = _consecutiveFailures switch
        {
            <= 0 => 1,
            1 => 2,
            2 => 4,
            _ => 8
        };

        var jitter = 0.9 + Random.Shared.NextDouble() * 0.2;
        var seconds = Math.Clamp(
            baseInterval * backoffFactor * jitter,
            SettingsStore.MinIntervalSeconds,
            SettingsStore.MaxIntervalSeconds);

        return TimeSpan.FromSeconds(seconds);
    }

    private async Task RefreshNowAsync()
    {
        try
        {
            var result = await RefreshAsync(_lifetimeCts.Token);
            if (result.IsSuccess)
                _consecutiveFailures = 0;
        }
        catch (OperationCanceledException)
        {
            // zanemari
        }
    }

    private async Task<PollResult> RefreshAsync(CancellationToken cancellationToken)
    {
        await _pollLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Novi dan (ponoć): prva provera novog dana je tihi baseline (bez notifikacije).
            if (_rollover.HasDateChanged())
                _detector.Reset();

            var settings = _settings;
            var checkedAt = DateTimeOffset.Now;
            PollResult result;

            try
            {
                var payload = await _api
                    .GetLicenceNotificationsAsync(settings.BaseUrl, cancellationToken)
                    .ConfigureAwait(false);

                // Ako su podešavanja promenjena dok je zahtev bio u toku, ignoriši zastareo odgovor.
                if (!ReferenceEquals(settings, _settings))
                    return Fail(PollStatus.Error, "Podešavanja su promenjena u toku provere.", checkedAt);

                var ids = payload.ItemIds ?? Array.Empty<long>();

                if (payload.Count < 0)
                    throw new InvalidDataException("Server je vratio negativan count.");
                if (ids.Count > MaxItemIds)
                    throw new InvalidDataException("Server je vratio previše itemIds.");
                if (ids.Count == 0 && payload.Count > 0)
                    throw new InvalidDataException("Server je vratio count > 0 bez itemIds.");

                var newIds = _detector.Process(ids);

                result = new PollResult
                {
                    Status = PollStatus.Ok,
                    Count = payload.Count,
                    NewItemIds = newIds,
                    TargetUrl = payload.TargetUrl ?? string.Empty,
                    CheckedAt = checkedAt
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                // HttpClient timeout
                result = Fail(PollStatus.ServerUnavailable, "Isteklo je vreme za odgovor servera.", checkedAt);
            }
            catch (HttpRequestException ex)
            {
                result = Fail(PollStatus.ServerUnavailable, ex.Message, checkedAt);
            }
            catch (NotificationApiException ex)
            {
                var unavailable = (int)ex.StatusCode >= 500
                                  || ex.StatusCode == HttpStatusCode.RequestTimeout
                                  || (int)ex.StatusCode == 429;

                result = Fail(unavailable ? PollStatus.ServerUnavailable : PollStatus.Error, ex.Message, checkedAt);
            }
            catch (Exception ex)
            {
                // neispravan JSON, prevelik odgovor, nekonzistentan payload, nevalidan URL i sl.
                result = Fail(PollStatus.Error, ex.Message, checkedAt);
            }

            _uiContext.Post(_ => HandlePollResult(result), null);
            return result;
        }
        finally
        {
            _pollLock.Release();
        }
    }

    private static PollResult Fail(PollStatus status, string message, DateTimeOffset checkedAt)
    {
        return new PollResult
        {
            Status = status,
            CheckedAt = checkedAt,
            ErrorMessage = message
        };
    }

    // ---------- UI (uvek na UI thread-u) ----------

    private void HandlePollResult(PollResult result)
    {
        if (_exiting)
            return;

        if (result.IsSuccess)
        {
            _lastCount = result.Count;
            if (!string.IsNullOrWhiteSpace(result.TargetUrl))
                _lastTargetUrl = result.TargetUrl;

            _countItem.Text = $"Broj licenci: {result.Count}";
            _statusItem.Text = $"Poslednja provera: {result.CheckedAt:HH:mm:ss}";
            UpdateIcon(result.Count, false);
            _icon.Text = Truncate($"{AppTitle}: {result.Count}", 63);

            if (result.NewCount > 0)
            {
                _icon.ShowBalloonTip(
                    8000,
                    AppTitle,
                    $"Novih licenci kojima danas ističe važnost: {result.NewCount} (ukupno {result.Count}).",
                    ToolTipIcon.Info);
            }
        }
        else
        {
            // Server down / greška: ne briše se prethodno stanje i ne šalje se notifikacija.
            _statusItem.Text = result.Status == PollStatus.ServerUnavailable
                ? $"Server nedostupan ({result.CheckedAt:HH:mm:ss})"
                : $"Greška ({result.CheckedAt:HH:mm:ss})";

            UpdateIcon(_lastCount, true);
            _icon.Text = Truncate(
                AppTitle + (result.Status == PollStatus.ServerUnavailable
                    ? ": server nedostupan"
                    : ": greška"),
                63);
        }
    }

    /// <summary>
    /// Ikonica se crta samo kada se promeni broj ili error stanje.
    /// </summary>
    private void UpdateIcon(int? count, bool isError)
    {
        if (_iconInitialized && _shownIconCount == count && _shownIconIsError == isError)
            return;

        var icon = TrayIconFactory.Create(count, isError);
        var old = _currentIcon;
        _currentIcon = icon;
        _icon.Icon = icon;
        old?.Dispose();
        _shownIconCount = count;
        _shownIconIsError = isError;
        _iconInitialized = true;
    }

    private void OpenSettings()
    {
        var window = new SettingsWindow(_settings);
        if (window.ShowDialog() != true || window.Result is null)
            return;

        try
        {
            _settingsStore.Save(window.Result);
            _settings = window.Result;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Greška pri čuvanju podešavanja: " + ex.Message,
                AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        try
        {
            AutoStartManager.SetEnabled(window.Result.StartWithWindows);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Podešavanja su sačuvana, ali auto-start nije mogao da se upiše: " + ex.Message,
                AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        RequestImmediateRefresh();
    }

    private void RequestImmediateRefresh()
    {
        _wakeRequested = true;
        WakePollingLoop();
    }

    private void WakePollingLoop()
    {
        lock (_delayLock)
        {
            try
            {
                _delayCts?.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // loop je upravo završava sa čekanjem
            }
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
            RequestImmediateRefresh();
    }

    private void OnNetworkAvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e)
    {
        if (e.IsAvailable)
            RequestImmediateRefresh();
    }

    private async void ExitApplication()
    {
        if (_exiting)
            return;

        _exiting = true;
        _icon.Visible = false;
        _lifetimeCts.Cancel();
        WakePollingLoop();

        try
        {
            // Sačekaj loop (i in-flight HTTP) najviše 2 sekunde, pa izađi.
            await Task.WhenAny(_loopTask, Task.Delay(TimeSpan.FromSeconds(2)));
        }
        catch
        {
            // zanemari pri izlasku
        }

        ExitThread();
    }

    private static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return;

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // otvaranje browsera nije kritično
        }
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
            _icon.Visible = false;
            _icon.Dispose();
            _menu.Dispose();
            _currentIcon?.Dispose();
            _httpClient.Dispose();
        }

        base.Dispose(disposing);
    }
}
