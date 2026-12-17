using System;
using Luxor.Controller;
using Luxor.Services;
using Luxor.Settings;
using Xunit;

namespace Luxor.Test;

public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Needs the real Windows APIs.";
        }
    }
}

/// <summary>Calls the real Windows APIs. The result depends on the display, but nothing may throw.</summary>
public class WindowsTests
{
    [WindowsFact]
    public void Reading_the_brightness_gives_a_percentage_or_nothing()
    {
        int? brightness = new WindowsDisplayController().GetBrightness();

        Assert.True(brightness is null or (>= 0 and <= 100));
    }

    [WindowsFact]
    public void The_identity_ramp_can_be_sent()
    {
        new WindowsDisplayController().SetGammaRamp(GammaRamp.WithBlueReduction(0));
    }

    [WindowsFact]
    public void Run_at_start_is_written_to_the_registry_and_removed()
    {
        var startup = new StartupServices($"LuxorTest-{Guid.NewGuid():N}");
        Assert.False(startup.IsEnabled);
        try
        {
            startup.SetEnabled(true);
            Assert.True(startup.IsEnabled);
        }
        finally
        {
            startup.SetEnabled(false);
        }

        Assert.False(startup.IsEnabled);
    }
}
