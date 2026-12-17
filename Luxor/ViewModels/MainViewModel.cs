using System;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Windows.Input;
using Luxor.Services;
using Luxor.Settings;
using ReactiveUI;

namespace Luxor.ViewModels;

public class MainViewModel : ViewModelBase
{
    private static readonly TimeSpan SliderDelay = TimeSpan.FromMilliseconds(50);

    private readonly ILuxorServices _luxorServices;
    private readonly IScheduler _uiScheduler;
    private int _brightness;
    private int _gamma;
    private TimeSpan _wakeUpTime;
    private TimeSpan _sleepTime;
    private bool _isDisabled;

    /// <param name="sliderScheduler">Where slider changes are sent to the display, so that slow drivers do not block the window.</param>
    /// <param name="uiScheduler">Where changes made by the schedule are shown.</param>
    public MainViewModel(
        ILuxorServices luxorServices,
        IStartupServices startupServices,
        IScheduler? sliderScheduler = null,
        IScheduler? uiScheduler = null)
    {
        _luxorServices = luxorServices;
        _wakeUpTime = luxorServices.WakeUpTime;
        _sleepTime = luxorServices.SleepTime;
        _isDisabled = luxorServices.IsDisabled;

        int? brightness = luxorServices.GetCurrentBrightness();
        IsBrightnessSupported = brightness.HasValue;
        _brightness = brightness ?? 100;

        sliderScheduler ??= RxApp.TaskpoolScheduler;
        _uiScheduler = uiScheduler ?? RxApp.MainThreadScheduler;

        // Skip(1): the first value is the current state, not a choice of the user.
        this.WhenAnyValue(x => x.Brightness)
            .Skip(1)
            .Throttle(SliderDelay, sliderScheduler)
            .Subscribe(luxorServices.SetMonitorBrightness);

        // The schedule owns the blue reduction while it is active, so the slider only applies when it is disabled.
        this.WhenAnyValue(x => x.Gamma)
            .Skip(1)
            .Throttle(SliderDelay, sliderScheduler)
            .Where(_ => IsDisabled)
            .Subscribe(luxorServices.SetBlueReduction);

        Observable.FromEvent<int>(h => luxorServices.BlueReductionApplied += h, h => luxorServices.BlueReductionApplied -= h)
            .ObserveOn(_uiScheduler)
            .Where(_ => !IsDisabled)
            .Subscribe(percent => Gamma = percent);

        BrightnessCommand = ReactiveCommand.Create(() => { Brightness = Brightness == 100 ? 0 : 100; });
        GammaCommand = ReactiveCommand.Create(() => { Gamma = Gamma == 100 ? 0 : 100; });
        SettingsCommand = ReactiveCommand.CreateFromTask(
            async () => { await ShowDialog.Handle(new SettingsViewModel(startupServices)); });
    }

    public ICommand BrightnessCommand { get; }
    public ICommand GammaCommand { get; }
    public ICommand SettingsCommand { get; }

    public Interaction<SettingsViewModel, SettingsViewModel?> ShowDialog { get; } = new();

    public bool IsBrightnessSupported { get; }

    public int Brightness
    {
        get => _brightness;
        set => this.RaiseAndSetIfChanged(ref _brightness, value);
    }

    /// <summary>Blue reduction, from 0 (normal colours) to 100 (no blue).</summary>
    public int Gamma
    {
        get => _gamma;
        set => this.RaiseAndSetIfChanged(ref _gamma, value);
    }

    public TimeSpan WakeUpTime
    {
        get => _wakeUpTime;
        set
        {
            this.RaiseAndSetIfChanged(ref _wakeUpTime, value);
            if (!_luxorServices.SetWakeUpTime(value))
            {
                // Later, because the picker ignores a change while it is still sending its own value.
                _uiScheduler.Schedule(() => WakeUpTime = _luxorServices.WakeUpTime);
            }
        }
    }

    public TimeSpan SleepTime
    {
        get => _sleepTime;
        set
        {
            this.RaiseAndSetIfChanged(ref _sleepTime, value);
            if (!_luxorServices.SetSleepTime(value))
            {
                _uiScheduler.Schedule(() => SleepTime = _luxorServices.SleepTime);
            }
        }
    }

    public bool IsDisabled
    {
        get => _isDisabled;
        set
        {
            if (_isDisabled == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _isDisabled, value);
            _luxorServices.SetIsDisabled(value);
            if (value)
            {
                Gamma = 0;
            }
        }
    }
}
