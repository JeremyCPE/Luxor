using System;

namespace Luxor.Services;

public interface ILuxorServices
{
    /// <summary>Raised with the blue reduction (0 to 100) each time it is applied to the display.</summary>
    event Action<int>? BlueReductionApplied;

    TimeSpan WakeUpTime { get; }
    TimeSpan SleepTime { get; }
    bool IsDisabled { get; }

    /// <summary>Starts to follow the schedule, unless the user disabled it.</summary>
    void Start();

    /// <returns>The brightness from 0 to 100, or null when the display does not expose it.</returns>
    int? GetCurrentBrightness();
    void SetMonitorBrightness(int brightness);
    void SetBlueReduction(int percent);

    /// <returns>False when the value is refused because both times would be equal.</returns>
    bool SetWakeUpTime(TimeSpan wakeUpTime);

    /// <inheritdoc cref="SetWakeUpTime"/>
    bool SetSleepTime(TimeSpan sleepTime);

    void SetIsDisabled(bool isDisabled);
}
