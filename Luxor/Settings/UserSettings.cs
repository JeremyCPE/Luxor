using System;

namespace Luxor.Settings;

public sealed class UserSettings
{
    public TimeSpan WakeUpTime { get; set; } = new(8, 0, 0);
    public TimeSpan SleepTime { get; set; } = new(21, 0, 0);
    public bool IsDisabled { get; set; }

    internal bool IsValid => WakeUpTime != SleepTime && IsTimeOfDay(WakeUpTime) && IsTimeOfDay(SleepTime);

    private static bool IsTimeOfDay(TimeSpan time) => time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
}
