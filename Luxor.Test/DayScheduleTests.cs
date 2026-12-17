using System;
using Luxor.Services;
using Xunit;

namespace Luxor.Test;

public class DayScheduleTests
{
    [Theory]
    [InlineData("08:00", "22:00", "08:00", 0)]
    [InlineData("08:00", "22:00", "10:00", 15)]
    [InlineData("08:00", "22:00", "22:00", 100)]
    [InlineData("08:00", "22:00", "01:39", 100)]
    [InlineData("08:00", "22:00", "07:59", 100)]
    [InlineData("08:00", "02:00", "08:00", 0)]
    [InlineData("08:00", "02:00", "14:00", 34)]
    [InlineData("08:00", "02:00", "02:00", 100)]
    [InlineData("08:00", "02:00", "05:00", 100)]
    [InlineData("22:00", "06:00", "23:00", 13)]
    [InlineData("22:00", "06:00", "02:00", 50)]
    public void Percentage_follows_the_day(string wakeUp, string sleep, string now, int expected)
    {
        Assert.Equal(expected, DaySchedule.CalculateTimePercentage(
            TimeSpan.Parse(wakeUp), TimeSpan.Parse(sleep), TimeSpan.Parse(now)));
    }

    [Fact]
    public void Percentage_stays_in_range_and_never_goes_down_between_wake_up_and_wake_up()
    {
        var day = TimeSpan.FromDays(1);
        for (int wakeUp = 0; wakeUp < 24 * 60; wakeUp += 45)
        {
            for (int sleep = 0; sleep < 24 * 60; sleep += 45)
            {
                if (wakeUp == sleep)
                {
                    continue;
                }

                int previous = 0;
                for (int elapsed = 0; elapsed < 24 * 60; elapsed += 10)
                {
                    var now = TimeSpan.FromMinutes((wakeUp + elapsed) % day.TotalMinutes);
                    int percentage = DaySchedule.CalculateTimePercentage(
                        TimeSpan.FromMinutes(wakeUp), TimeSpan.FromMinutes(sleep), now);
                    Assert.InRange(percentage, previous, 100);
                    previous = percentage;
                }
            }
        }
    }

    [Fact]
    public void Equal_times_are_refused()
    {
        Assert.Throws<ArgumentException>(() =>
            DaySchedule.CalculateTimePercentage(TimeSpan.FromHours(8), TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }
}
