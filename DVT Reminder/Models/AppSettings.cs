using System;
using System.Collections.Generic;
using DVTReminder.Helpers;

namespace DVTReminder.Models;

/// <summary>Who is shown doing the built-in exercises (issue 28).</summary>
public enum ExerciseFigure
{
    Male,
    Female
}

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

    // The version of the built-in exercise list these settings have had (SettingsManager.CurrentDefaultExercisesVersion).
    // Missing in files saved before 1.4.1, so it reads as 0 and the newer built-in exercises are added once (issue 24).
    public int DefaultExercisesVersion { get; set; } = 0;

    // Which set of built-in pictures to show; ExerciseImages.Resolve applies it.  Missing in older files, so Male.
    public ExerciseFigure ExerciseFigure { get; set; } = ExerciseFigure.Male;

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
    /// Sets an interval outside the limits back to its default, and replaces missing lists, so settings edited by
    /// hand or saved by an older version can't stop the app starting.  Returns true when anything was changed.
    /// </summary>
    public bool Normalise()
    {
        bool changed = false;

        // A null in the file deserialises to a null list or entry, which fails later with a null reference (issue 14).
        if (Exercises == null)
        {
            Exercises = SettingsManager.GetDefaultExercises();
            changed = true;
        }
        else if (Exercises.RemoveAll(e => e == null) > 0)
        {
            changed = true;
        }

        if (ScheduledAlarms == null)
        {
            ScheduledAlarms = new();
            changed = true;
        }
        else if (ScheduledAlarms.RemoveAll(a => a == null) > 0)
        {
            changed = true;
        }

        if (FiredAlarmsToday == null)
        {
            FiredAlarmsToday = new();
            changed = true;
        }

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

        if (!Enum.IsDefined(ExerciseFigure))
        {
            ExerciseFigure = ExerciseFigure.Male;
            changed = true;
        }

        return changed;
    }
}
