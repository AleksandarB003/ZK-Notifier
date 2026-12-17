using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Net.Http;
using System.Windows.Forms;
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

    private volatile AppSettings _settings;
    private Icon? _currentIcon;
    private CancellationTokenSource? _delayCts;
    private int? _lastCount;
    private string _lastTargetUrl = string.Empty;
    private bool _exiting;

    public TrayApplicationContext()
    {
        _settingsStore = new SettingsStore(SettingsStore.DefaultPath);
        var loaded = _settingsStore.Load();
        _settings = SettingsStore.TryValidate(loaded, out _)
            ? SettingsStore.Normalize(loaded)
            : new AppSettings();

        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _api = new NotificationApiClient(_httpClient);
        _rollover = new DateRolloverWatcher(() => DateTimeOffset.Now);

        _icon = new NotifyIcon { Visible = true, Text = AppTitle };
        _currentIcon = TrayIconFactory.Create(null);
        _icon.Icon = _currentIcon;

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

        _ = Task.Run(() => PollingLoopAsync(_lifetimeCts.Token));
    }

    // ---------- Polling ----------

    private async Task PollingLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await RefreshAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                // RefreshAsync već hvata greške; ovo je samo zaštita za loop.
            }

            var interval = Math.Clamp(
                _settings.IntervalSeconds,
                SettingsStore.MinIntervalSeconds,
                SettingsStore.MaxIntervalSeconds);
            var delay = TimeSpan.FromSeconds(interval);

            var delayCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            lock (_delayLock)
                _delayCts = delayCts;

            try
            {
                await Task.Delay(delay, delayCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                // podešavanja su promenjena → odmah nova provera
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

    private async Task RefreshNowAsync()
    {
        try
        {
            await RefreshAsync(_lifetimeCts.Token);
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

                var newIds = _detector.Process(payload.ItemIds ?? Array.Empty<long>());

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
                // neispravan JSON, nevalidan URL i sl.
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
            SetIcon(TrayIconFactory.Create(result.Count));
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

            SetIcon(TrayIconFactory.Create(_lastCount, isError: true));
            _icon.Text = Truncate(
                AppTitle + (result.Status == PollStatus.ServerUnavailable
                    ? ": server nedostupan"
                    : ": greška"),
                63);
        }
    }

    private void SetIcon(Icon icon)
    {
        var old = _currentIcon;
        _currentIcon = icon;
        _icon.Icon = icon;
        old?.Dispose();
    }

    private void OpenSettings()
    {
        var window = new SettingsWindow(_settings);
        if (window.ShowDialog() == true && window.Result is not null)
        {
            try
            {
                _settingsStore.Save(window.Result);
                _settings = window.Result;
                WakePollingLoop();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Greška pri čuvanju podešavanja: " + ex.Message,
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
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

    private void ExitApplication()
    {
        if (_exiting)
            return;

        _exiting = true;
        _lifetimeCts.Cancel();
        WakePollingLoop();
        _icon.Visible = false;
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
        if (disposing)
        {
            _icon.Visible = false;
            _icon.Dispose();
            _menu.Dispose();
            _currentIcon?.Dispose();
            _httpClient.Dispose();
        }

        base.Dispose(disposing);
    }
}
