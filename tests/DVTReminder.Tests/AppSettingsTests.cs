using DVTReminder.Models;

namespace DVTReminder.Tests;

/// <summary>The interval limits and the repair of settings edited by hand or saved by an older version (issues 13, 14).</summary>
public class AppSettingsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(1439)]
    [InlineData(1440)]
    public void IsValidInterval_AcceptsValuesWithinTheLimits(int minutes)
    {
        Assert.True(AppSettings.IsValidInterval(minutes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void IsValidInterval_RefusesValuesOutsideTheLimits(int minutes)
    {
        Assert.False(AppSettings.IsValidInterval(minutes));
    }

    [Fact]
    public void Normalise_LeavesValidSettingsUnchanged()
    {
        var settings = new AppSettings { ReminderIntervalMinutes = 45, CliveIntervalMinutes = 120 };

        Assert.False(settings.Normalise());
        Assert.Equal(45, settings.ReminderIntervalMinutes);
        Assert.Equal(120, settings.CliveIntervalMinutes);
        Assert.Equal(ExerciseFigure.Male, settings.ExerciseFigure);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1440)]
    public void Normalise_KeepsIntervalsAtTheLimits(int minutes)
    {
        var settings = new AppSettings { ReminderIntervalMinutes = minutes, CliveIntervalMinutes = minutes };

        Assert.False(settings.Normalise());
        Assert.Equal(minutes, settings.ReminderIntervalMinutes);
        Assert.Equal(minutes, settings.CliveIntervalMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    [InlineData(-5)]
    [InlineData(int.MaxValue)]
    public void Normalise_SetsAReminderIntervalOutOfRangeToItsDefault(int minutes)
    {
        var settings = new AppSettings { ReminderIntervalMinutes = minutes, CliveIntervalMinutes = 120 };

        Assert.True(settings.Normalise());
        Assert.Equal(AppSettings.DefaultReminderIntervalMinutes, settings.ReminderIntervalMinutes);
        Assert.Equal(120, settings.CliveIntervalMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    [InlineData(-5)]
    [InlineData(int.MaxValue)]
    public void Normalise_SetsACliveIntervalOutOfRangeToItsDefault(int minutes)
    {
        var settings = new AppSettings { ReminderIntervalMinutes = 45, CliveIntervalMinutes = minutes };

        Assert.True(settings.Normalise());
        Assert.Equal(AppSettings.DefaultCliveIntervalMinutes, settings.CliveIntervalMinutes);
        Assert.Equal(45, settings.ReminderIntervalMinutes);
    }

    [Fact]
    public void Normalise_ReplacesMissingExercisesWithTheBuiltInOnes()
    {
        var settings = new AppSettings { Exercises = null! };

        Assert.True(settings.Normalise());
        Assert.NotNull(settings.Exercises);
        Assert.NotEmpty(settings.Exercises);
    }

    [Fact]
    public void Normalise_RemovesMissingExercises()
    {
        var exercise = new Exercise { Name = "Ankle Circles" };
        var settings = new AppSettings { Exercises = new() { null!, exercise, null! } };

        Assert.True(settings.Normalise());
        Assert.Equal(new[] { exercise }, settings.Exercises);
    }

    [Fact]
    public void Normalise_ReplacesMissingAlarmLists()
    {
        var settings = new AppSettings { ScheduledAlarms = null!, FiredAlarmsToday = null! };

        Assert.True(settings.Normalise());
        Assert.Empty(settings.ScheduledAlarms);
        Assert.Empty(settings.FiredAlarmsToday);
    }

    [Fact]
    public void Normalise_RemovesMissingAlarms()
    {
        var alarm = new ScheduledAlarm();
        var settings = new AppSettings { ScheduledAlarms = new() { null!, alarm } };

        Assert.True(settings.Normalise());
        Assert.Equal(new[] { alarm }, settings.ScheduledAlarms);
    }

    [Fact]
    public void Normalise_SetsAnUndefinedFigureToMale()
    {
        var settings = new AppSettings { ExerciseFigure = (ExerciseFigure)5 };

        Assert.True(settings.Normalise());
        Assert.Equal(ExerciseFigure.Male, settings.ExerciseFigure);
    }

    [Fact]
    public void Normalise_ReplacesMissingUpdateSettingsWithTheCheckOn()
    {
        var settings = new AppSettings { Updates = null! };

        Assert.True(settings.Normalise());
        Assert.True(settings.Updates.CheckAutomatically);
        Assert.Equal(string.Empty, settings.Updates.AvailableVersion);
    }

    [Fact]
    public void Normalise_ReplacesMissingUpdateVersions()
    {
        var settings = new AppSettings { Updates = new UpdateSettings { AvailableVersion = null!, NotifiedVersion = null! } };

        Assert.True(settings.Normalise());
        Assert.Equal(string.Empty, settings.Updates.AvailableVersion);
        Assert.Equal(string.Empty, settings.Updates.NotifiedVersion);
    }

    [Fact]
    public void Normalise_ReportsNoChangeTheSecondTime()
    {
        var settings = new AppSettings { ReminderIntervalMinutes = 0, Exercises = null! };

        Assert.True(settings.Normalise());
        Assert.False(settings.Normalise());
    }
}
