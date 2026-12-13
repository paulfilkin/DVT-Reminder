using System;

namespace DVTReminder.Models;

public enum ReminderMode
{
    Interval,
    Scheduled,
    Both
}

[Flags]
public enum DaysOfWeek
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekends = Saturday | Sunday,
    Every = Weekdays | Weekends
}

public class ScheduledAlarm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Label { get; set; } = "Alarm";
    public int Hour { get; set; } = 9;
    public int Minute { get; set; } = 0;
    public DaysOfWeek RepeatDays { get; set; } = DaysOfWeek.Weekdays;
    public int ExerciseIndex { get; set; } = 0;
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets the time as a TimeSpan for comparison.
    /// </summary>
    public TimeSpan Time => new TimeSpan(Hour, Minute, 0);

    /// <summary>
    /// Gets a formatted time string (e.g., "09:30").
    /// </summary>
    public string TimeDisplay => $"{Hour:D2}:{Minute:D2}";

    /// <summary>
    /// Gets a short description of repeat days.
    /// </summary>
    public string RepeatDisplay
    {
        get
        {
            if (RepeatDays == DaysOfWeek.Every) return "Every day";
            if (RepeatDays == DaysOfWeek.Weekdays) return "Weekdays";
            if (RepeatDays == DaysOfWeek.Weekends) return "Weekends";
            if (RepeatDays == DaysOfWeek.None) return "Never";

            var days = new System.Collections.Generic.List<string>();
            if (RepeatDays.HasFlag(DaysOfWeek.Monday)) days.Add("Mon");
            if (RepeatDays.HasFlag(DaysOfWeek.Tuesday)) days.Add("Tue");
            if (RepeatDays.HasFlag(DaysOfWeek.Wednesday)) days.Add("Wed");
            if (RepeatDays.HasFlag(DaysOfWeek.Thursday)) days.Add("Thu");
            if (RepeatDays.HasFlag(DaysOfWeek.Friday)) days.Add("Fri");
            if (RepeatDays.HasFlag(DaysOfWeek.Saturday)) days.Add("Sat");
            if (RepeatDays.HasFlag(DaysOfWeek.Sunday)) days.Add("Sun");

            return string.Join(", ", days);
        }
    }

    /// <summary>
    /// Checks if this alarm should fire for the given day of week.
    /// </summary>
    public bool ShouldFireOn(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => RepeatDays.HasFlag(DaysOfWeek.Monday),
            DayOfWeek.Tuesday => RepeatDays.HasFlag(DaysOfWeek.Tuesday),
            DayOfWeek.Wednesday => RepeatDays.HasFlag(DaysOfWeek.Wednesday),
            DayOfWeek.Thursday => RepeatDays.HasFlag(DaysOfWeek.Thursday),
            DayOfWeek.Friday => RepeatDays.HasFlag(DaysOfWeek.Friday),
            DayOfWeek.Saturday => RepeatDays.HasFlag(DaysOfWeek.Saturday),
            DayOfWeek.Sunday => RepeatDays.HasFlag(DaysOfWeek.Sunday),
            _ => false
        };
    }

    /// <summary>
    /// Creates a deep copy of this alarm.
    /// </summary>
    public ScheduledAlarm Clone() => new ScheduledAlarm
    {
        Id = Guid.NewGuid(),
        Label = Label,
        Hour = Hour,
        Minute = Minute,
        RepeatDays = RepeatDays,
        ExerciseIndex = ExerciseIndex,
        IsEnabled = IsEnabled
    };

    /// <summary>
    /// Calculates the next DateTime this alarm will fire, given the current time.
    /// Returns DateTime.MaxValue if the alarm is disabled or has no repeat days.
    /// </summary>
    public DateTime GetNextFiringTime(DateTime now)
    {
        if (!IsEnabled || RepeatDays == DaysOfWeek.None)
            return DateTime.MaxValue;

        var alarmTime = Time;
        var today = now.DayOfWeek;
        var currentTime = now.TimeOfDay;

        // Check today first (if alarm time hasn't passed)
        if (ShouldFireOn(today) && alarmTime > currentTime)
        {
            return now.Date.Add(alarmTime);
        }

        // Check the next 7 days
        for (int i = 1; i <= 7; i++)
        {
            var checkDate = now.Date.AddDays(i);
            var checkDay = checkDate.DayOfWeek;
            
            if (ShouldFireOn(checkDay))
            {
                return checkDate.Add(alarmTime);
            }
        }

        return DateTime.MaxValue;
    }

    /// <summary>
    /// Calculates the next firing time, excluding alarms that have already fired today.
    /// </summary>
    public DateTime GetNextFiringTime(DateTime now, System.Collections.Generic.List<Guid> firedToday)
    {
        if (!IsEnabled || RepeatDays == DaysOfWeek.None)
            return DateTime.MaxValue;

        var alarmTime = Time;
        var today = now.DayOfWeek;
        var currentTime = now.TimeOfDay;

        // Check today first (if alarm time hasn't passed and hasn't fired)
        if (ShouldFireOn(today) && alarmTime > currentTime && !firedToday.Contains(Id))
        {
            return now.Date.Add(alarmTime);
        }

        // Check the next 7 days
        for (int i = 1; i <= 7; i++)
        {
            var checkDate = now.Date.AddDays(i);
            var checkDay = checkDate.DayOfWeek;
            
            if (ShouldFireOn(checkDay))
            {
                return checkDate.Add(alarmTime);
            }
        }

        return DateTime.MaxValue;
    }
}
