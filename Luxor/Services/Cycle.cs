using System;
using System.Diagnostics;
using System.Threading;

namespace Luxor.Services;

/// <summary>Runs an action immediately, then at a fixed interval until it is stopped.</summary>
public sealed class Cycle : IDisposable
{
    private readonly Action _action;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _interval;
    private ITimer? _timer;

    public Cycle(Action action, TimeProvider timeProvider, TimeSpan interval)
    {
        _action = action;
        _timeProvider = timeProvider;
        _interval = interval;
    }

    public bool IsRunning => _timer is not null;

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _timer = _timeProvider.CreateTimer(_ => Run(), null, _interval, _interval);
        Run();
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => Stop();

    private void Run()
    {
        try
        {
            _action();
        }
        catch (Exception ex)
        {
            // One failed update must not end the schedule.
            Trace.TraceError($"Luxor could not update the display: {ex}");
        }
    }
}
