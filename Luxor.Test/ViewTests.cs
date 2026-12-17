using System;
using System.Reactive.Concurrency;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.ReactiveUI;
using Avalonia.Threading;
using Luxor.Services;
using Luxor.Settings;
using Luxor.Test;
using Luxor.ViewModels;
using Luxor.Views;
using Microsoft.Extensions.Time.Testing;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace Luxor.Test;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions())
        .WithInterFont()
        .UseReactiveUI();
}

/// <summary>Runs the real views in a headless window, with a fake display behind them.</summary>
public sealed class ViewTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeDisplay _display = new();
    private readonly FakeStartup _startup = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 15, 14, 30, 0, TimeSpan.Zero));
    private readonly HistoricalScheduler _sliderScheduler = new();
    private LuxorServices? _services;

    public void Dispose()
    {
        _services?.Dispose();
        _folder.Dispose();
    }

    private (MainView View, MainViewModel ViewModel) Show()
    {
        _services = new LuxorServices(_display, new UserSettingsServices(_folder.ConfigPath), _time);
        var viewModel = new MainViewModel(_services, _startup, _sliderScheduler);
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        _services.Start();
        Dispatcher.UIThread.RunJobs();
        return ((MainView)window.Content!, viewModel);
    }

    private void WaitForSliders()
    {
        _sliderScheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        Dispatcher.UIThread.RunJobs();
    }

    private static T Find<T>(Control view, string name) where T : Control => view.FindControl<T>(name)!;

    [AvaloniaFact]
    public void The_window_shows_the_schedule_and_locks_the_colour_slider()
    {
        var (view, _) = Show();

        Assert.Equal(50, Find<Slider>(view, "GammaSlider").Value);
        Assert.False(Find<Slider>(view, "GammaSlider").IsEffectivelyEnabled);
        Assert.Equal(TimeSpan.FromHours(8), Find<TimePicker>(view, "WakeUpPicker").SelectedTime);
        Assert.Equal(TimeSpan.FromHours(21), Find<TimePicker>(view, "SleepPicker").SelectedTime);
    }

    [AvaloniaFact]
    public void Opening_the_window_does_not_change_the_brightness()
    {
        Show();
        _display.Brightness = 42;

        WaitForSliders();

        Assert.Equal(42, _display.Brightness);
    }

    [AvaloniaFact]
    public void The_brightness_slider_changes_the_display()
    {
        var (view, _) = Show();
        Assert.Equal(60, Find<Slider>(view, "BrightnessSlider").Value);

        Find<Slider>(view, "BrightnessSlider").Value = 25;
        WaitForSliders();

        Assert.Equal(25, _display.Brightness);
    }

    [AvaloniaFact]
    public void A_display_without_brightness_control_is_explained()
    {
        _display.Brightness = null;

        var (view, _) = Show();

        Assert.False(Find<Slider>(view, "BrightnessSlider").IsEffectivelyEnabled);
        Assert.True(Find<TextBlock>(view, "BrightnessHint").IsVisible);
    }

    [AvaloniaFact]
    public void The_colours_can_be_adjusted_by_hand_once_the_schedule_is_disabled()
    {
        var (view, viewModel) = Show();

        viewModel.IsDisabled = true;
        WaitForSliders();
        Assert.Equal(0, _display.LastBlueReduction);

        Find<Slider>(view, "GammaSlider").Value = 70;
        WaitForSliders();
        Assert.Equal(70, _display.LastBlueReduction);

        viewModel.IsDisabled = false;
        WaitForSliders();
        Assert.Equal(50, _display.LastBlueReduction);
        Assert.Equal(50, Find<Slider>(view, "GammaSlider").Value);
    }

    [AvaloniaFact]
    public void A_refused_time_goes_back_to_the_time_in_use()
    {
        var (view, _) = Show();
        var picker = Find<TimePicker>(view, "WakeUpPicker");

        picker.SelectedTime = TimeSpan.FromHours(21);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TimeSpan.FromHours(8), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void The_settings_button_opens_the_settings()
    {
        var (view, viewModel) = Show();

        viewModel.SettingsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        var window = Assert.Single(((Window)TopLevel.GetTopLevel(view)!).OwnedWindows);
        Assert.IsType<Views.Settings>(window);
        window.Close();
    }

    [AvaloniaFact]
    public void Run_at_start_is_only_changed_when_the_settings_are_saved()
    {
        var viewModel = new SettingsViewModel(_startup);
        var window = new Views.Settings { DataContext = viewModel };
        window.Show();

        Find<CheckBox>(window, "RunAtStartBox").IsChecked = true;
        Assert.False(_startup.IsEnabled);

        viewModel.SaveChangesCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(_startup.IsEnabled);
        Assert.True(viewModel.IsSaved);
    }
}
