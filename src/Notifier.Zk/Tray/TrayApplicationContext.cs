using System.Diagnostics;
using System.Net.Http;
using Notifier.Zk.Api;
using Notifier.Zk.Logic;
using Notifier.Zk.Models;
using Notifier.Zk.Settings;

namespace Notifier.Zk.Tray;

public sealed class TrayApplicationContext : ApplicationContext
{
    private const string EndpointPath = "/api/notifications/zk";

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly CancellationTokenSource _cts = new();
    private readonly PollService _pollService;
    private readonly AppSettings _settings;
    private readonly NotifyIcon _icon;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly ToolStripMenuItem _countItem = new("Broj zadataka: -") { Enabled = false };
    private readonly ToolStripMenuItem _checkedItem = new("Poslednja provera: -") { Enabled = false };
    private readonly ToolStripMenuItem _openItem = new("Otvori ZK") { Enabled = false };
    private string _targetUrl = string.Empty;

    public TrayApplicationContext()
    {
        _settings = new SettingsStore(SettingsStore.DefaultPath).Load();
        _pollService = new PollService(new NotificationApiClient(_http, EndpointPath), () => DateTimeOffset.Now);

        _openItem.Click += (_, _) => OpenTarget();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_countItem);
        menu.Items.Add(_checkedItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Proveri sada", null, async (_, _) => await CheckAsync());
        menu.Items.Add(_openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Izlaz", null, (_, _) => ExitThread());

        _icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "ZK Notifier",
            ContextMenuStrip = menu,
            Visible = true
        };

        _timer = new System.Windows.Forms.Timer { Interval = _settings.IntervalSeconds * 1000 };
        _timer.Tick += async (_, _) => await CheckAsync();
        _timer.Start();

        _ = CheckAsync();
    }

    private async Task CheckAsync()
    {
        try
        {
            var result = await _pollService.CheckAsync(_settings.BaseUrl, _cts.Token);
            ShowResult(result);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void ShowResult(PollResult result)
    {
        var time = result.CheckedAt.ToString("HH:mm:ss");

        if (result.Status == PollStatus.Ok)
        {
            _targetUrl = result.TargetUrl;
            _openItem.Enabled = true;
            _countItem.Text = $"Broj zadataka: {result.Count}";
            _checkedItem.Text = $"Poslednja provera: {time}";
            _icon.Text = $"ZK Notifier: zadataka danas {result.Count}";
            return;
        }

        var problem = result.Status == PollStatus.ServerUnavailable
            ? "Server nije dostupan"
            : "Greška pri proveri";
        _checkedItem.Text = $"{problem} ({time})";
        _icon.Text = $"ZK Notifier: {problem}";
    }

    private void OpenTarget()
    {
        if (UrlPolicy.TryCreateSafeBrowserUri(_targetUrl, out var uri))
            Process.Start(new ProcessStartInfo(uri!.AbsoluteUri) { UseShellExecute = true });
    }

    protected override void ExitThreadCore()
    {
        _cts.Cancel();
        _timer.Dispose();
        _icon.Visible = false;
        _icon.Dispose();
        _http.Dispose();
        base.ExitThreadCore();
    }
}