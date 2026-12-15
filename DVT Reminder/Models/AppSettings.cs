using System;
using System.Collections.Generic;

namespace DVTReminder.Models;

public class AppSettings
{
    // Limits for both intervals, in minutes.  DispatcherTimer throws on an interval below 0 or over Int32.MaxValue
    // milliseconds, so a value outside these must never reach a timer (issue 13).
    public const int MinIntervalMinutes = 1;
    public const int MaxIntervalMinutes = 1440;
    public const int DefaultReminderIntervalMinutes = 30;
    public const int DefaultCliveIntervalMinutes = 90;

    public int TargetMonitorIndex { get; set; } = 0;
    public int ReminderIntervalMinutes { get; set; } = DefaultReminderIntervalMinutes;
    public int CurrentExerciseIndex { get; set; } = 0;
    public List<Exercise> Exercises { get; set; } = new();

    // Clive the blood clot tracking
    public DateTime LastActivityReset { get; set; } = DateTime.Now;
    public DateTime LastStartDate { get; set; } = DateTime.Today;
    public int CliveIntervalMinutes { get; set; } = DefaultCliveIntervalMinutes;

    // Reminder mode: Interval (default) or Scheduled
    public ReminderMode ReminderMode { get; set; } = ReminderMode.Interval;
    public List<ScheduledAlarm> ScheduledAlarms { get; set; } = new();

    // Track which alarms have fired today (reset daily)
    public DateTime LastAlarmCheckDate { get; set; } = DateTime.Today;
    public List<Guid> FiredAlarmsToday { get; set; } = new();

    /// <summary>True when a number of minutes is within the interval limits.</summary>
    public static bool IsValidInterval(int minutes) => minutes >= MinIntervalMinutes && minutes <= MaxIntervalMinutes;

    /// <summary>
    /// Sets an interval outside the limits back to its default, so settings edited by hand or saved by an older
    /// version can't stop the app starting.  Returns true when anything was changed.
    /// </summary>
    public bool Normalise()
    {
        bool changed = false;

        if (!IsValidInterval(ReminderIntervalMinutes))
        {
            ReminderIntervalMinutes = DefaultReminderIntervalMinutes;
            changed = true;
        }

        if (!IsValidInterval(CliveIntervalMinutes))
        {
            CliveIntervalMinutes = DefaultCliveIntervalMinutes;
            changed = true;
        }

        return changed;
    }
}
