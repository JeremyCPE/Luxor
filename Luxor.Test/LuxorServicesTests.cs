using System;
using Luxor.Services;
using Luxor.Settings;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Luxor.Test;

public sealed class LuxorServicesTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeDisplay _display = new();

    // Default schedule: wake up at 8:00, sleep at 21:00. 14:30 is halfway.
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 15, 14, 30, 0, TimeSpan.Zero));

    private LuxorServices CreateServices() => new(_display, new UserSettingsServices(_folder.ConfigPath), _time);

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Start_applies_the_schedule_immediately_then_follows_the_clock()
    {
        using var services = CreateServices();

        services.Start();
        Assert.Equal(50, _display.LastBlueReduction);

        _time.Advance(TimeSpan.FromHours(6.5));
        Assert.Equal(100, _display.LastBlueReduction);

        _time.Advance(TimeSpan.FromHours(11));
        Assert.Equal(0, _display.LastBlueReduction);
    }

    [Fact]
    public void Switching_the_schedule_off_and_on_keeps_a_single_cycle()
    {
        using var services = CreateServices();
        services.Start();
        for (int i = 0; i < 10; i++)
        {
            services.SetIsDisabled(true);
            services.SetIsDisabled(false);
        }

        _display.Ramps.Clear();
        _time.Advance(LuxorServices.UpdateInterval);

        Assert.Single(_display.Ramps);
    }

    [Fact]
    public void Disabling_restores_the_colours_and_stops_the_updates()
    {
        using var services = CreateServices();
        services.Start();

        services.SetIsDisabled(true);
        Assert.Equal(0, _display.LastBlueReduction);

        _display.Ramps.Clear();
        _time.Advance(TimeSpan.FromHours(1));
        Assert.Empty(_display.Ramps);
    }

    [Fact]
    public void Closing_the_application_restores_the_colours()
    {
        var services = CreateServices();
        services.Start();

        services.Dispose();
        Assert.Equal(0, _display.LastBlueReduction);

        _display.Ramps.Clear();
        services.SetBlueReduction(80);
        _time.Advance(TimeSpan.FromHours(1));
        services.Dispose();
        Assert.Empty(_display.Ramps);
    }

    [Fact]
    public void A_display_error_does_not_stop_the_schedule()
    {
        using var services = CreateServices();
        _display.ThrowsOnGamma = true;
        services.Start();
        _time.Advance(LuxorServices.UpdateInterval);

        _display.ThrowsOnGamma = false;
        _time.Advance(LuxorServices.UpdateInterval);

        Assert.Equal(51, _display.LastBlueReduction);
    }

    [Fact]
    public void New_times_are_applied_immediately_and_saved()
    {
        using (var services = CreateServices())
        {
            services.Start();
            Assert.True(services.SetWakeUpTime(TimeSpan.FromHours(14.5)));
            Assert.Equal(0, _display.LastBlueReduction);
            Assert.True(services.SetSleepTime(TimeSpan.FromHours(23)));
        }

        using var restarted = CreateServices();
        Assert.Equal(TimeSpan.FromHours(14.5), restarted.WakeUpTime);
        Assert.Equal(TimeSpan.FromHours(23), restarted.SleepTime);
    }

    [Fact]
    public void Equal_times_are_refused()
    {
        using var services = CreateServices();

        Assert.False(services.SetWakeUpTime(services.SleepTime));
        Assert.False(services.SetSleepTime(services.WakeUpTime));
        Assert.Equal(TimeSpan.FromHours(8), services.WakeUpTime);
        Assert.Equal(TimeSpan.FromHours(21), services.SleepTime);
    }

    [Fact]
    public void A_disabled_schedule_stays_disabled_after_a_restart()
    {
        using (var services = CreateServices())
        {
            services.SetIsDisabled(true);
        }

        _display.Ramps.Clear();
        using (var restarted = CreateServices())
        {
            restarted.Start();
            _time.Advance(TimeSpan.FromHours(1));
        }

        Assert.Empty(_display.Ramps);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Brightness_out_of_range_is_refused(int brightness)
    {
        using var services = CreateServices();

        Assert.Throws<ArgumentOutOfRangeException>(() => services.SetMonitorBrightness(brightness));
        Assert.Equal(60, _display.Brightness);
    }

    [Fact]
    public void Brightness_is_sent_to_the_display()
    {
        using var services = CreateServices();

        services.SetMonitorBrightness(35);

        Assert.Equal(35, services.GetCurrentBrightness());
    }
}
