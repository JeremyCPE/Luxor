using System;

namespace Luxor.Services;

public static class DaySchedule
{
    private static readonly TimeSpan OneDay = TimeSpan.FromDays(1);

    /// <summary>
    /// How far the day has progressed, from 0 at wake-up to 100 at bedtime. It stays at 100 until the next wake-up.
    /// </summary>
    public static int CalculateTimePercentage(TimeSpan wakeUpTime, TimeSpan sleepTime, TimeSpan currentTime)
    {
        if (wakeUpTime == sleepTime)
        {
            throw new ArgumentException("Wake-up time and sleep time must be different.", nameof(sleepTime));
        }

        // Bedtime can be after midnight.
        if (sleepTime < wakeUpTime)
        {
            sleepTime += OneDay;
        }

        if (currentTime < wakeUpTime)
        {
            currentTime += OneDay;
        }

        double percentage = (currentTime - wakeUpTime) / (sleepTime - wakeUpTime) * 100;
        return (int)Math.Ceiling(Math.Min(percentage, 100));
    }
}
