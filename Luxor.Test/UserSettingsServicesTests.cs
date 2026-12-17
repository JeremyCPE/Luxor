using System;
using System.IO;
using Luxor.Settings;
using Xunit;

namespace Luxor.Test;

public sealed class UserSettingsServicesTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Saved_settings_can_be_read_back()
    {
        var services = new UserSettingsServices(_folder.ConfigPath);

        Assert.True(services.Save(new UserSettings
        {
            WakeUpTime = new TimeSpan(6, 45, 0),
            SleepTime = new TimeSpan(0, 30, 0),
            IsDisabled = true
        }));

        var settings = services.Load();
        Assert.Equal(new TimeSpan(6, 45, 0), settings.WakeUpTime);
        Assert.Equal(new TimeSpan(0, 30, 0), settings.SleepTime);
        Assert.True(settings.IsDisabled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"WakeUpTime":"08:00:00","SleepTime":"08:00:00"}""")]
    [InlineData("""{"WakeUpTime":"-01:00:00","SleepTime":"21:00:00"}""")]
    [InlineData("""{"WakeUpTime":"08:00:00","SleepTime":"1.02:00:00"}""")]
    public void A_missing_or_unusable_file_gives_the_default_settings(string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_folder.ConfigPath)!);
            File.WriteAllText(_folder.ConfigPath, content);
        }

        var settings = new UserSettingsServices(_folder.ConfigPath).Load();

        Assert.Equal(TimeSpan.FromHours(8), settings.WakeUpTime);
        Assert.Equal(TimeSpan.FromHours(21), settings.SleepTime);
        Assert.False(settings.IsDisabled);
    }

    [Fact]
    public void A_failed_save_is_reported()
    {
        Directory.CreateDirectory(_folder.ConfigPath);

        Assert.False(new UserSettingsServices(_folder.ConfigPath).Save(new UserSettings()));
    }
}
