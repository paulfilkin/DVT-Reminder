using System;
using System.Collections.Generic;

namespace DVTReminder.Models;

public class AppSettings
{
    public int TargetMonitorIndex { get; set; } = 0;
    public int ReminderIntervalMinutes { get; set; } = 30;
    public int CurrentExerciseIndex { get; set; } = 0;
    public List<Exercise> Exercises { get; set; } = new();

    // Clive the blood clot tracking
    public DateTime LastActivityReset { get; set; } = DateTime.Now;
    public DateTime LastStartDate { get; set; } = DateTime.Today;
    public int CliveIntervalMinutes { get; set; } = 90;

    // Reminder mode: Interval (default) or Scheduled
    public ReminderMode ReminderMode { get; set; } = ReminderMode.Interval;
    public List<ScheduledAlarm> ScheduledAlarms { get; set; } = new();

    // Track which alarms have fired today (reset daily)
    public DateTime LastAlarmCheckDate { get; set; } = DateTime.Today;
    public List<Guid> FiredAlarmsToday { get; set; } = new();
}
