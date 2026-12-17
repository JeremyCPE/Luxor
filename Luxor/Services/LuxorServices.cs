using System;
using System.Threading;
using Luxor.Controller;
using Luxor.Settings;

namespace Luxor.Services;

public sealed class LuxorServices : ILuxorServices, IDisposable
{
    public static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private readonly IDisplayController _display;
    private readonly UserSettingsServices _settingsServices;
    private readonly TimeProvider _timeProvider;
    private readonly UserSettings _userSettings;
    private readonly Cycle _cycle;
    private bool _isGammaChanged;
    private bool _isDisposed;

    public LuxorServices(IDisplayController display, UserSettingsServices settingsServices, TimeProvider timeProvider)
    {
        _display = display;
        _settingsServices = settingsServices;
        _timeProvider = timeProvider;
        _userSettings = settingsServices.Load();
        _cycle = new Cycle(ApplySchedule, timeProvider, UpdateInterval);
    }

    public event Action<int>? BlueReductionApplied;

    public TimeSpan WakeUpTime => _userSettings.WakeUpTime;
    public TimeSpan SleepTime => _userSettings.SleepTime;
    public bool IsDisabled => _userSettings.IsDisabled;

    public void Start()
    {
        lock (_gate)
        {
            if (!IsDisabled)
            {
                _cycle.Start();
            }
        }
    }

    public int? GetCurrentBrightness() => _display.GetBrightness();

    public void SetMonitorBrightness(int brightness)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(brightness);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(brightness, 100);
        _display.SetBrightness(brightness);
    }

    public void SetBlueReduction(int percent)
    {
        var ramp = GammaRamp.WithBlueReduction(percent);
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _isGammaChanged = true;
            _display.SetGammaRamp(ramp);
            BlueReductionApplied?.Invoke(percent);
        }
    }

    public bool SetWakeUpTime(TimeSpan wakeUpTime) => SetTimes(wakeUpTime, SleepTime);

    public bool SetSleepTime(TimeSpan sleepTime) => SetTimes(WakeUpTime, sleepTime);

    public void SetIsDisabled(bool isDisabled)
    {
        lock (_gate)
        {
            if (isDisabled == IsDisabled)
            {
                return;
            }

            _userSettings.IsDisabled = isDisabled;
            _settingsServices.Save(_userSettings);
            if (isDisabled)
            {
                _cycle.Stop();
                SetBlueReduction(0);
            }
            else
            {
                _cycle.Start();
            }
        }
    }

    /// <summary>Stops the schedule and gives the display its normal colours back.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _cycle.Dispose();
            if (_isGammaChanged)
            {
                SetBlueReduction(0);
            }

            _isDisposed = true;
        }
    }

    private bool SetTimes(TimeSpan wakeUpTime, TimeSpan sleepTime)
    {
        lock (_gate)
        {
            if (wakeUpTime == sleepTime)
            {
                return false;
            }

            _userSettings.WakeUpTime = wakeUpTime;
            _userSettings.SleepTime = sleepTime;
            _settingsServices.Save(_userSettings);
            ApplySchedule();
            return true;
        }
    }

    private void ApplySchedule()
    {
        lock (_gate)
        {
            // A timer callback can still be waiting for the lock when the cycle stops.
            if (_cycle.IsRunning)
            {
                SetBlueReduction(DaySchedule.CalculateTimePercentage(
                    WakeUpTime, SleepTime, _timeProvider.GetLocalNow().TimeOfDay));
            }
        }
    }
}
