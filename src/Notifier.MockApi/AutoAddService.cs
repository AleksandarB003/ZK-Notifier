namespace Notifier.MockApi;

/// <summary>
/// Dev simulator: automatski dodaje novu licencu u LicenceState na svakih N sekundi
/// (ili samo jednom, ako repeat=false).
/// </summary>
public sealed class AutoAddService : IDisposable
{
    private readonly LicenceState _state;
    private readonly object _sync = new();
    private CancellationTokenSource? _cts;
    private Task? _task;

    public AutoAddService(LicenceState state)
    {
        _state = state;
    }

    public int? ActiveSeconds { get; private set; }
    public bool Repeating { get; private set; }

    public void Start(int seconds, bool repeat)
    {
        Stop();

        var cts = new CancellationTokenSource();
        lock (_sync)
        {
            _cts = cts;
            ActiveSeconds = seconds;
            Repeating = repeat;
        }

        _task = Task.Run(() => RunAsync(seconds, repeat, cts));
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        Task? task;

        lock (_sync)
        {
            cts = _cts;
            task = _task;
            _cts = null;
            _task = null;
            ActiveSeconds = null;
            Repeating = false;
        }

        if (cts is null)
            return;

        cts.Cancel();
        try
        {
            task?.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
            // zanemari pri zaustavljanju
        }
        cts.Dispose();
    }

    private async Task RunAsync(int seconds, bool repeat, CancellationTokenSource source)
    {
        try
        {
            do
            {
                await Task.Delay(TimeSpan.FromSeconds(seconds), source.Token).ConfigureAwait(false);
                _state.AddNextItem();
            }
            while (repeat && !source.Token.IsCancellationRequested);
        }
        catch (OperationCanceledException)
        {
            // zaustavljeno
        }
        finally
        {
            lock (_sync)
            {
                if (ReferenceEquals(_cts, source))
                {
                    _cts = null;
                    _task = null;
                    ActiveSeconds = null;
                    Repeating = false;
                }
            }
        }
    }

    public void Dispose() => Stop();
}
