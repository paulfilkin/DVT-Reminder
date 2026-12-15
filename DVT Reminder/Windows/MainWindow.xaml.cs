using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DVTReminder.Helpers;
using DVTReminder.Models;
using DVTReminder.Updates;
using Hardcodet.Wpf.TaskbarNotification;

namespace DVTReminder.Windows;

public partial class MainWindow : Window
{
    private TaskbarIcon? _trayIcon;
    private string? _corruptSettingsBackup;
    private DispatcherTimer _reminderTimer;
    private DispatcherTimer _countdownTimer;
    private AppSettings _settings;
    private DateTime _nextReminderTime;
    private DateTime _nextScheduledAlarmTime = DateTime.MaxValue;
    private bool _isClosing;
    private static readonly Random _random = new();
    
    // Track pending interval reminder when a scheduled alarm takes priority
    private bool _hasPendingIntervalReminder;
    private bool _isShowingScheduledAlarm;
    
    // Track pending scheduled alarm when window is busy (e.g., CliveDialog open)
    private ScheduledAlarm? _pendingScheduledAlarm;

    // How many of the app's modal windows are open (Settings, the Clive question, message boxes).  A reminder due
    // while one is open is held and shown when it closes, as a modal window disables the reminder (issue 16).
    private int _modalDepth;
    private bool IsModalOpen => _modalDepth > 0;

    // The open Settings window, so the tray brings it forward instead of opening a second one (issue 16)
    private SettingsWindow? _settingsWindow;

    // The automatic update check (issue 11): a minute after start-up, then every 24 hours, or an hour after a
    // failed check.  The tray menu's install item shows while a newer version is known.
    private readonly DispatcherTimer _updateTimer;
    private bool _checkingForUpdates;
    private System.Windows.Controls.MenuItem? _installUpdateItem;

    // Counts exercise pictures loaded, so a custom picture that finishes late doesn't replace a newer one
    private int _imageLoadId;

    // The reminder's size in DIPs as designed in MainWindow.xaml.  WPF changes Width and Height to follow the
    // window's pixel size, which can be wrong after a missed scaling change, so it is kept from the start (issue 5).
    private readonly Size _designSize;

    // Shuffle bags for random message selection without repeats
    private List<int> _cliveMessageBag = new();
    private List<int> _doubleBookedMessageBag = new();

    // Double-booked messages (shown when interval and scheduled reminders clash)
    private static readonly string[] DoubleBookedMessages =
    {
        "Looks like you double-booked yourself! Another reminder was waiting...",
        "Busy schedule? Here's another reminder that was queued up!",
        "Two reminders, one moment! Here's the next one...",
        "Clive's been busy - another reminder was in the queue!",
        "Double reminder time! This one was waiting patiently...",
        "Your health reminders are stacking up! Here's the next one...",
        "Back-to-back reminders! Someone's popular with their health app...",
        "Reminder collision detected! Serving up the next one...",
        "Timing clash sorted - here's your interval reminder!",
        "Two birds, one stone! Another reminder ready for you..."
    };

    // Clive's warning messages
    private static readonly string[] CliveMessages =
    {
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Be honest - Clive knows! Ignoring the warning signs won't fool your circulatory system. DVT can lead to serious complications including pulmonary embolism.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's watching! Your veins can't be fooled by a fib. Blood clots don't care about good intentions - they care about actual movement.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive takes this personally. Lying to a blood clot is like lying to yourself - the consequences are entirely yours to deal with.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Fun fact: Clive has friends. They're called PE (Pulmonary Embolism). You don't want to meet them. Be honest!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's not angry, just disappointed. And potentially dangerous. Your honesty today keeps your blood flowing tomorrow.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Remember: Clive is a symptom, not the problem. The real issue is stagnant blood. Only genuine movement fixes that!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clicking Yes without actually exercising? That's between you and your cardiovascular system. Spoiler: it always finds out.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's seen it all before. The shortcuts, the excuses. He's still here. Get moving properly and he'll back off!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's not here to make friends. He's here because your blood stopped moving. Prove him wrong - honestly!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Your legs have approximately 100,000 miles of blood vessels. Clive only needs one blocked one. Don't give him the opportunity.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive doesn't do negotiations. He does coagulation. Make sure you've actually earned this reset!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Think of Clive as your body's honesty test. Cheat now, and the only person you're fooling is the one who needs working legs.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's cousins live in your lungs. They're called pulmonary emboli, and they'd love a family reunion. Keep moving to keep them apart!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Dehydration thickens your blood. Sitting slows it down. Lying about exercise does nothing. Clive appreciates honesty.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive formed because you forgot to move. He'll dissolve when you remember. But only if you actually did the work!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Your heart pumps 2,000 gallons of blood daily. It's doing its job. Have you done yours? Be honest!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive's not malicious - he's just chemistry. Stagnant blood plus dehydration equals clot. Only real movement changes the equation.",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Hospital visits are longer than 15-minute exercise breaks. Choose wisely, and choose honestly!",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Clive doesn't care about your deadlines, your meetings, or your excuses. He only cares about blood flow. Did you actually move?",
        
        "Have you completed 15 minutes of vigorous exercise and had a drink of water?\n\n⚠️ Every hour of sitting increases clot risk. Every lie to Clive increases it more. Your circulatory system is keeping score!"
    };

    /// <summary>
    /// Gets a random message from the Clive messages using shuffle bag approach.
    /// Each message is used once before any repeats.
    /// </summary>
    private string GetRandomCliveMessage()
    {
        if (_cliveMessageBag.Count == 0)
        {
            // Refill and shuffle the bag
            _cliveMessageBag = Enumerable.Range(0, CliveMessages.Length).ToList();
            ShuffleList(_cliveMessageBag);
        }
        
        int index = _cliveMessageBag[0];
        _cliveMessageBag.RemoveAt(0);
        return CliveMessages[index];
    }

    /// <summary>
    /// Gets a random message from the double-booked messages using shuffle bag approach.
    /// Each message is used once before any repeats.
    /// </summary>
    private string GetRandomDoubleBookedMessage()
    {
        if (_doubleBookedMessageBag.Count == 0)
        {
            // Refill and shuffle the bag
            _doubleBookedMessageBag = Enumerable.Range(0, DoubleBookedMessages.Length).ToList();
            ShuffleList(_doubleBookedMessageBag);
        }
        
        int index = _doubleBookedMessageBag[0];
        _doubleBookedMessageBag.RemoveAt(0);
        return DoubleBookedMessages[index];
    }

    /// <summary>
    /// Fisher-Yates shuffle algorithm.
    /// </summary>
    private static void ShuffleList<T>(List<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = _random.Next(n + 1);
            (list[k], list[n]) = (list[n], list[k]);
        }
    }

    // Win32 API declarations for window management.  AttachThreadInput is not used: it ties the app's input to the
    // program in front, and can hang both if that program stops responding (issue 16).
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    // SetWindowPos constants
    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;

    public MainWindow()
    {
        InitializeComponent();
        _designSize = new Size(Width, Height);

        _settings = SettingsManager.Load();

        // Kept for MainWindow_Loaded, which tells the user once the window exists (issue 14)
        _corruptSettingsBackup = SettingsManager.LastLoadProblem == SettingsLoadProblem.Corrupt
            ? SettingsManager.CorruptBackupPath
            : null;

        // Check for daily reset
        CheckDailyReset();
        
        _trayIcon = (TaskbarIcon?)TryFindResource("TrayIcon");

        // Set up reminder timer (used for interval mode)
        _reminderTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(_settings.ReminderIntervalMinutes)
        };
        _reminderTimer.Tick += (s, e) => RunTick("the reminder timer", () => ReminderTimer_Tick(s, e));

        // Set up countdown timer (updates every second, also checks scheduled alarms)
        _countdownTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _countdownTimer.Tick += (s, e) => RunTick("the countdown timer", () => CountdownTimer_Tick(s, e));

        // The automatic update check (issue 11)
        _installUpdateItem = _trayIcon?.ContextMenu?.Items.OfType<System.Windows.Controls.MenuItem>()
            .FirstOrDefault(item => item.Name == "InstallUpdateItem");
        _updateTimer = new DispatcherTimer { Interval = UpdateService.FirstCheckAfter };
        _updateTimer.Tick += (s, e) => RunTick("the update timer", UpdateTimer_Tick);

        // Start minimised to tray
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        
        // Initial Clive update
        UpdateCliveImage();
    }

    /// <summary>
    /// Resets Clive and fired alarms if this is the first start of a new day.
    /// </summary>
    private void CheckDailyReset()
    {
        if (_settings.LastStartDate.Date < DateTime.Today)
        {
            _settings.LastActivityReset = DateTime.Now;
            _settings.LastStartDate = DateTime.Today;
            _settings.FiredAlarmsToday.Clear();
            _settings.LastAlarmCheckDate = DateTime.Today;
            SettingsManager.Save(_settings);
        }
        
        // Also check alarm date separately
        if (_settings.LastAlarmCheckDate.Date < DateTime.Today)
        {
            _settings.FiredAlarmsToday.Clear();
            _settings.LastAlarmCheckDate = DateTime.Today;
            SettingsManager.Save(_settings);
        }
    }

    /// <summary>
    /// Gets the current Clive image path based on elapsed time and configured interval.
    /// </summary>
    private string GetCliveImagePath()
    {
        var elapsed = DateTime.Now - _settings.LastActivityReset;
        var interval = _settings.CliveIntervalMinutes;
        string imageName;

        if (elapsed.TotalMinutes < interval)
            imageName = "0-1.png";
        else if (elapsed.TotalMinutes < interval * 2)
            imageName = "1-2.png";
        else
            imageName = "2-3.png";

        return $"pack://application:,,,/Images/{imageName}";
    }

    /// <summary>
    /// Updates Clive's image based on time since last activity reset.
    /// Uses configurable interval (default 90 mins) for each warning level:
    /// 0 to interval: 0-1.png (healthy)
    /// interval to 2x interval: 1-2.png (warning)  
    /// 2x interval+: 2-3.png (danger)
    /// </summary>
    private void UpdateCliveImage()
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(GetCliveImagePath(), UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            CliveImage.Source = bitmap;
        }
        catch
        {
            // Image not found - Clive will be invisible
        }
    }

    /// <summary>
    /// Handles clicking on Clive - shows confirmation dialog and resets if confirmed.
    /// </summary>
    private void Clive_Click(object sender, MouseButtonEventArgs e)
    {
        var message = GetRandomCliveMessage();
        var cliveImagePath = GetCliveImagePath();

        var dialog = new CliveDialog(message, cliveImagePath);
        dialog.Owner = this;
        ShowModal(() => dialog.ShowDialog());

        if (dialog.UserConfirmed)
        {
            _settings.LastActivityReset = DateTime.Now;
            SettingsManager.Save(_settings);
            UpdateCliveImage();

            _trayIcon?.ShowBalloonTip(
                "Clive Reset!",
                "Great work! Keep up the movement and hydration.",
                BalloonIcon.Info);
        }

        // Show a reminder that came due while the dialog was open
        ShowPendingReminders();
    }

    /// <summary>Shows one of the app's modal windows, holding reminders until it closes (issue 16).</summary>
    private T ShowModal<T>(Func<T> show)
    {
        _modalDepth++;
        try
        {
            return show();
        }
        finally
        {
            _modalDepth--;
        }
    }

    /// <summary>
    /// Shows a message box owned by the reminder when it is showing, so it can't open behind it, and holds
    /// reminders while it is open (issue 16).
    /// </summary>
    private void ShowMessage(string text, string caption, MessageBoxImage image)
    {
        ShowModal(() => IsVisible
            ? MessageBox.Show(this, text, caption, MessageBoxButton.OK, image)
            : MessageBox.Show(text, caption, MessageBoxButton.OK, image));
    }

    /// <summary>
    /// Shows a reminder held while a modal window was open: a scheduled alarm first, as it is likely to be
    /// time-sensitive, then an interval reminder.  With a reminder already on screen, a message says another was
    /// waiting.  Returns true when one was shown.
    /// </summary>
    private bool ShowPendingReminders()
    {
        if (IsModalOpen || _isClosing)
            return false;

        bool reminderShowing = IsVisible;

        if (_pendingScheduledAlarm != null)
        {
            var alarm = _pendingScheduledAlarm;
            _pendingScheduledAlarm = null;

            if (reminderShowing)
                ShowMessage(GetRandomDoubleBookedMessage(), "Scheduled Reminder!", MessageBoxImage.Information);

            ShowReminderForAlarm(alarm);
            return true;
        }

        if (_hasPendingIntervalReminder)
        {
            _hasPendingIntervalReminder = false;

            if (reminderShowing)
                ShowMessage(GetRandomDoubleBookedMessage(), "Double Reminder!", MessageBoxImage.Information);

            // Go straight to the next exercise, without hiding first
            ShowReminder();
            return true;
        }

        return false;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Hide to tray on startup
        Hide();
        StartTimers();

        // Updates (issue 11): installers from an earlier update go, a version found earlier is offered, and the
        // automatic check starts
        UpdateService.CleanTempFolder();
        ShowKnownUpdate();
        RestartUpdateTimer();

        // Show balloon tip
        _trayIcon?.ShowBalloonTip(
            "DVT Reminder Running",
            GetStartupMessage(),
            BalloonIcon.Info);

        if (_corruptSettingsBackup != null)
        {
            var backup = _corruptSettingsBackup;
            _corruptSettingsBackup = null;
            ShowMessage(
                "Your settings file couldn't be read, so DVT Reminder has started with the default settings.\n\n" +
                $"The old file has been kept as:\n{backup}",
                "Settings Reset",
                MessageBoxImage.Warning);
            ShowPendingReminders();
        }
    }

    private string GetStartupMessage()
    {
        bool useInterval = _settings.ReminderMode == ReminderMode.Interval || _settings.ReminderMode == ReminderMode.Both;
        bool useScheduled = _settings.ReminderMode == ReminderMode.Scheduled || _settings.ReminderMode == ReminderMode.Both;
        
        if (useInterval && useScheduled)
        {
            var enabledAlarms = _settings.ScheduledAlarms.Count(a => a.IsEnabled);
            return $"Reminders every {_settings.ReminderIntervalMinutes} minutes + {enabledAlarms} scheduled alarm(s).";
        }
        else if (useScheduled)
        {
            var enabledAlarms = _settings.ScheduledAlarms.Count(a => a.IsEnabled);
            return $"Running with {enabledAlarms} scheduled alarm(s).";
        }
        else
        {
            return $"Reminders every {_settings.ReminderIntervalMinutes} minutes.";
        }
    }

    private void StartTimers()
    {
        _countdownTimer.Start();
        
        bool useInterval = _settings.ReminderMode == ReminderMode.Interval || _settings.ReminderMode == ReminderMode.Both;
        bool useScheduled = _settings.ReminderMode == ReminderMode.Scheduled || _settings.ReminderMode == ReminderMode.Both;
        
        if (useInterval)
        {
            _reminderTimer.Interval = TimeSpan.FromMinutes(_settings.ReminderIntervalMinutes);
            _reminderTimer.Start();
            _nextReminderTime = DateTime.Now.AddMinutes(_settings.ReminderIntervalMinutes);
        }
        else
        {
            _reminderTimer.Stop();
        }
        
        if (useScheduled)
        {
            UpdateNextScheduledAlarmTime();
        }
    }

    private void ResetTimer()
    {
        bool useInterval = _settings.ReminderMode == ReminderMode.Interval || _settings.ReminderMode == ReminderMode.Both;
        bool useScheduled = _settings.ReminderMode == ReminderMode.Scheduled || _settings.ReminderMode == ReminderMode.Both;
        
        if (useInterval)
        {
            _reminderTimer.Stop();
            _reminderTimer.Interval = TimeSpan.FromMinutes(_settings.ReminderIntervalMinutes);
            _reminderTimer.Start();
            _nextReminderTime = DateTime.Now.AddMinutes(_settings.ReminderIntervalMinutes);
        }
        
        if (useScheduled)
        {
            UpdateNextScheduledAlarmTime();
        }
    }

    /// <summary>
    /// Finds and sets the next scheduled alarm time for countdown display.
    /// </summary>
    private void UpdateNextScheduledAlarmTime()
    {
        var now = DateTime.Now;
        var today = now.DayOfWeek;
        
        // Find next alarm that hasn't fired today
        var nextAlarm = _settings.ScheduledAlarms
            .Where(a => a.IsEnabled && a.ShouldFireOn(today) && !_settings.FiredAlarmsToday.Contains(a.Id))
            .Where(a => a.Time > now.TimeOfDay)
            .OrderBy(a => a.Time)
            .FirstOrDefault();

        if (nextAlarm != null)
        {
            _nextScheduledAlarmTime = DateTime.Today.Add(nextAlarm.Time);
        }
        else
        {
            // No more alarms today - show tomorrow's first alarm
            var tomorrow = (DayOfWeek)(((int)today + 1) % 7);
            var tomorrowAlarm = _settings.ScheduledAlarms
                .Where(a => a.IsEnabled && a.ShouldFireOn(tomorrow))
                .OrderBy(a => a.Time)
                .FirstOrDefault();

            if (tomorrowAlarm != null)
            {
                _nextScheduledAlarmTime = DateTime.Today.AddDays(1).Add(tomorrowAlarm.Time);
            }
            else
            {
                _nextScheduledAlarmTime = DateTime.MaxValue;
            }
        }
        
        // For scheduled-only mode, also update main reminder time
        if (_settings.ReminderMode == ReminderMode.Scheduled)
        {
            _nextReminderTime = _nextScheduledAlarmTime;
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isClosing)
        {
            e.Cancel = true;
            
            // Clear flags when window is hidden
            _isShowingScheduledAlarm = false;
            _hasPendingIntervalReminder = false;
            _pendingScheduledAlarm = null;

            Hide();
        }
    }

    /// <summary>
    /// Runs a timer tick and reports any error.  A DispatcherTimer whose Tick throws is never restarted, so without
    /// this one error would stop the reminders for good (issue 12).
    /// </summary>
    private static void RunTick(string timer, Action tick)
    {
        try
        {
            tick();
        }
        catch (Exception ex)
        {
            App.ReportError($"Unexpected error in {timer}; it kept running", ex);
        }
    }

    private void CountdownTimer_Tick(object? sender, EventArgs e)
    {
        // Determine next reminder time (minimum of interval and scheduled)
        DateTime nextTime = _nextReminderTime;
        if (_settings.ReminderMode == ReminderMode.Both && _nextScheduledAlarmTime < nextTime)
        {
            nextTime = _nextScheduledAlarmTime;
        }
        else if (_settings.ReminderMode == ReminderMode.Scheduled)
        {
            nextTime = _nextScheduledAlarmTime;
        }
        
        // Update countdown display
        if (nextTime != DateTime.MaxValue)
        {
            var remaining = nextTime - DateTime.Now;
            if (remaining.TotalSeconds > 0)
            {
                if (remaining.TotalHours >= 1)
                    CountdownText.Text = $"Next reminder in: {(int)remaining.TotalHours}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
                else
                    CountdownText.Text = $"Next reminder in: {remaining.Minutes:D2}:{remaining.Seconds:D2}";
            }
        }
        else
        {
            CountdownText.Text = "No alarms scheduled";
        }
        
        // Update Clive periodically (every minute is enough)
        if (DateTime.Now.Second == 0)
        {
            UpdateCliveImage();
        }

        // Check scheduled alarms (for Scheduled or Both modes)
        if (_settings.ReminderMode == ReminderMode.Scheduled || _settings.ReminderMode == ReminderMode.Both)
        {
            CheckScheduledAlarms();
        }
    }

    /// <summary>
    /// Checks if any scheduled alarms should fire now.
    /// </summary>
    private void CheckScheduledAlarms()
    {
        var now = DateTime.Now;
        var today = now.DayOfWeek;
        var currentTime = now.TimeOfDay;

        // Reset fired alarms if it's a new day
        if (_settings.LastAlarmCheckDate.Date < DateTime.Today)
        {
            _settings.FiredAlarmsToday.Clear();
            _settings.LastAlarmCheckDate = DateTime.Today;
            SettingsManager.Save(_settings);
        }

        foreach (var alarm in _settings.ScheduledAlarms)
        {
            if (!alarm.IsEnabled) continue;
            if (!alarm.ShouldFireOn(today)) continue;
            if (_settings.FiredAlarmsToday.Contains(alarm.Id)) continue;

            // Check if alarm time has been reached (within a 60-second window)
            var alarmTime = alarm.Time;
            var diff = (currentTime - alarmTime).TotalSeconds;
            
            if (diff >= 0 && diff < 60)
            {
                // Mark alarm as fired
                _settings.FiredAlarmsToday.Add(alarm.Id);
                SettingsManager.Save(_settings);
                
                // If one of the app's modal windows is open, queue the alarm for later
                if (IsModalOpen)
                {
                    _pendingScheduledAlarm = alarm;
                }
                else
                {
                    ShowReminderForAlarm(alarm);
                }
                
                UpdateNextScheduledAlarmTime();
                break; // Only fire one alarm at a time
            }
        }
    }

    private void ReminderTimer_Tick(object? sender, EventArgs e)
    {
        // If a scheduled alarm is currently showing, queue this interval reminder
        if (_isShowingScheduledAlarm)
        {
            _hasPendingIntervalReminder = true;
            // Reset the interval timer so it doesn't keep firing
            _nextReminderTime = DateTime.Now.AddMinutes(_settings.ReminderIntervalMinutes);
            return;
        }

        // A modal window disables the reminder, so showing it now would leave it frozen on screen (issue 16).
        // Hold it until the window closes.
        if (IsModalOpen)
        {
            _hasPendingIntervalReminder = true;
            _nextReminderTime = DateTime.Now.AddMinutes(_settings.ReminderIntervalMinutes);
            return;
        }

        ShowReminder();
    }

    /// <summary>
    /// Shows reminder for a specific scheduled alarm.
    /// </summary>
    private void ShowReminderForAlarm(ScheduledAlarm alarm)
    {
        if (_isClosing) return;

        try
        {
            _isShowingScheduledAlarm = true;
            UpdateCliveImage();

            // Get the specific exercise for this alarm
            if (alarm.ExerciseIndex >= 0 && alarm.ExerciseIndex < _settings.Exercises.Count)
            {
                var exercise = _settings.Exercises[alarm.ExerciseIndex];
                LoadExerciseIntoUI(exercise);
            }
            else if (_settings.Exercises.Count > 0)
            {
                // Fallback to first exercise
                LoadExerciseIntoUI(_settings.Exercises[0]);
            }
            else
            {
                // No exercises at all - show generic message
                ExerciseNameText.Text = alarm.Label;
                ExerciseDescriptionText.Text = "Scheduled reminder";
                ImageBorder.Visibility = Visibility.Collapsed;
            }

            // Shown like an interval reminder: on top, without taking keyboard focus (issue 16)
            ShowAndPositionWindow(stealFocus: false);
        }
        catch (Exception ex)
        {
            _isShowingScheduledAlarm = false;
            Log.Error($"Couldn't show the scheduled reminder at {alarm.TimeDisplay}", ex);
            App.ShowError("DVT Reminder couldn't show a scheduled reminder.");
        }
    }

    private void ShowReminder(bool stealFocus = false)
    {
        // Don't show if window is closing
        if (_isClosing) return;
        
        try
        {
            // Update Clive's state
            UpdateCliveImage();
            
            // Load current exercise (cycling through only those included in interval)
            if (_settings.Exercises.Count > 0)
            {
                var exercise = GetNextIntervalExercise();
                if (exercise != null)
                {
                    LoadExerciseIntoUI(exercise);
                    SettingsManager.Save(_settings);
                }
                else
                {
                    // No exercises included in interval rotation - show generic message
                    ExerciseNameText.Text = "Time to Move!";
                    ExerciseDescriptionText.Text = "Take a short break and move around. All exercises are set to scheduled alarms only.";
                    ImageBorder.Visibility = Visibility.Collapsed;
                }
            }

            ShowAndPositionWindow(stealFocus);

            // Reset the countdown
            _nextReminderTime = DateTime.Now.AddMinutes(_settings.ReminderIntervalMinutes);
        }
        catch (Exception ex)
        {
            Log.Error("Couldn't show the reminder", ex);
            App.ShowError("DVT Reminder couldn't show the reminder.");
        }
    }

    /// <summary>
    /// Gets the next exercise that is included in the interval rotation.
    /// Advances CurrentExerciseIndex to point to the following included exercise.
    /// Returns null if no exercises are included in interval.
    /// </summary>
    private Exercise? GetNextIntervalExercise()
    {
        if (_settings.Exercises.Count == 0)
            return null;

        // Find exercises included in interval
        var includedCount = _settings.Exercises.Count(e => e.IncludeInInterval);
        if (includedCount == 0)
            return null;

        // Find the next included exercise starting from current index
        int startIndex = _settings.CurrentExerciseIndex;
        int index = startIndex;
        
        do
        {
            if (index >= _settings.Exercises.Count)
                index = 0;
                
            if (_settings.Exercises[index].IncludeInInterval)
            {
                var exercise = _settings.Exercises[index];
                
                // Advance to next included exercise for next time
                int nextIndex = (index + 1) % _settings.Exercises.Count;
                while (!_settings.Exercises[nextIndex].IncludeInInterval && nextIndex != index)
                {
                    nextIndex = (nextIndex + 1) % _settings.Exercises.Count;
                }
                _settings.CurrentExerciseIndex = nextIndex;
                
                return exercise;
            }
            
            index = (index + 1) % _settings.Exercises.Count;
        }
        while (index != startIndex);

        return null;
    }

    private void LoadExerciseIntoUI(Exercise exercise)
    {
        ExerciseNameText.Text = exercise.Name;
        ExerciseDescriptionText.Text = exercise.Description;

        // A newer exercise replaces any picture still loading for the one before
        int loadId = ++_imageLoadId;
        ExerciseImage.Source = null;
        ImageBorder.Visibility = Visibility.Collapsed;

        // Load image if exists
        if (string.IsNullOrEmpty(exercise.ImagePath))
            return;

        try
        {
            // The chosen figure's picture for a built-in exercise (issue 28)
            var imagePath = ExerciseImages.Resolve(exercise.ImagePath, _settings.ExerciseFigure)!;

            if (imagePath.StartsWith("pack://"))
            {
                // Built into the app: loaded now
                ExerciseImage.Source = ExerciseImages.LoadResource(imagePath);
                ImageBorder.Visibility = Visibility.Visible;
            }
            else
            {
                // A file the user chose: loaded off the UI thread and added when ready (issue 16)
                LoadCustomPicture(loadId, exercise.Name, imagePath);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"Couldn't load the picture for \"{exercise.Name}\": {exercise.ImagePath}", ex);
        }
    }

    private async void LoadCustomPicture(int loadId, string exerciseName, string imagePath)
    {
        try
        {
            var bitmap = await ExerciseImages.LoadFileAsync(imagePath);
            if (bitmap == null || loadId != _imageLoadId)
                return;

            ExerciseImage.Source = bitmap;
            ImageBorder.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Log.Warning($"Couldn't load the picture for \"{exerciseName}\": {imagePath}", ex);
        }
    }

    private void ShowAndPositionWindow(bool stealFocus = false)
    {
        // Show window; Show() activates it unless told not to, which would take keyboard focus (issue 16)
        ShowActivated = stealFocus;
        Show();
        WindowState = WindowState.Normal;

        if (stealFocus)
        {
            // Manual trigger from the tray, which lets the app take the foreground
            Activate();
        }
        else
        {
            // Automatic reminder - show on top but don't steal focus
            ShowWithoutActivating();
        }

        // Position after layout is complete
        Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                MonitorHelper.CenterWindowOnMonitor(this, _settings.TargetMonitorIndex, _designSize);
            }
            catch (Exception ex)
            {
                // Positioning failed, window is still visible
                Log.Warning($"Couldn't position the reminder on monitor {_settings.TargetMonitorIndex}", ex);
            }
        }), DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Shows the window on top without stealing keyboard focus.
    /// </summary>
    private void ShowWithoutActivating()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        // Bring to top without activating (stealing focus)
        SetWindowPos(handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOMOVE | SWP_NOSIZE);
        
        // Remove topmost status so other windows can go on top if user wants
        SetWindowPos(handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);
    }

    private void ImMoving_Click(object sender, RoutedEventArgs e)
    {
        var message = GetRandomCliveMessage();
        var cliveImagePath = GetCliveImagePath();

        var dialog = new CliveDialog(message, cliveImagePath);
        dialog.Owner = this;
        ShowModal(() => dialog.ShowDialog());

        if (dialog.UserConfirmed)
        {
            // User confirmed vigorous exercise - reset Clive
            _settings.LastActivityReset = DateTime.Now;
            SettingsManager.Save(_settings);
            UpdateCliveImage();
            
            _trayIcon?.ShowBalloonTip(
                "Clive Reset!",
                "Great work! Keep up the movement and hydration.",
                BalloonIcon.Info);
        }
        else
        {
            string message2 = _settings.ReminderMode == ReminderMode.Interval
                ? $"See you in {_settings.ReminderIntervalMinutes} minutes. Remember to do some vigorous exercise!"
                : "See you at the next scheduled alarm. Remember to do some vigorous exercise!";
            
            _trayIcon?.ShowBalloonTip(
                "Keep Moving!",
                message2,
                BalloonIcon.Info);
        }
        
        // Clear the scheduled alarm flag
        _isShowingScheduledAlarm = false;

        // Show a waiting scheduled alarm or interval reminder, with a double-booked message
        if (ShowPendingReminders())
            return; // Don't hide - we're showing another reminder

        Hide();
        ResetTimer();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        // The tray menu still works while Settings is open: bring it forward rather than open a second (issue 16)
        if (_settingsWindow != null)
        {
            _settingsWindow.Activate();
            return;
        }

        var settingsWindow = new SettingsWindow(_settings, CheckForUpdatesAsync);
        if (IsVisible)
        {
            // Opened from the reminder: over the reminder
            settingsWindow.Owner = this;
        }
        else
        {
            // Opened from the tray with the reminder hidden: centred on the reminder's monitor, not wherever the
            // hidden reminder was last
            settingsWindow.WindowStartupLocation = WindowStartupLocation.Manual;
            settingsWindow.Loaded += (_, _) =>
            {
                try
                {
                    MonitorHelper.CenterWindowOnMonitor(settingsWindow, _settings.TargetMonitorIndex);
                }
                catch (Exception ex)
                {
                    Log.Warning($"Couldn't position Settings on monitor {_settings.TargetMonitorIndex}", ex);
                }
            };
        }

        _settingsWindow = settingsWindow;
        bool? saved;
        try
        {
            saved = ShowModal(() => settingsWindow.ShowDialog());
        }
        finally
        {
            _settingsWindow = null;
        }

        if (saved == true)
        {
            _settings = SettingsManager.Load();

            // Restart timers with new settings
            _reminderTimer.Stop();
            _countdownTimer.Stop();
            StartTimers();

            // The automatic update check may have been turned on or off
            if (!_settings.Updates.CheckAutomatically)
                _updateTimer.Stop();
            else if (!_updateTimer.IsEnabled)
                RestartUpdateTimer();
            ShowKnownUpdate();
        }

        // Show a reminder that came due while Settings was open
        ShowPendingReminders();
    }

    // ---- Updates (issue 11, TDD 7.11) ----

    /// <summary>Starts the automatic check a minute from now, when it is turned on.</summary>
    private void RestartUpdateTimer()
    {
        _updateTimer.Stop();
        if (!_settings.Updates.CheckAutomatically || _isClosing)
            return;
        _updateTimer.Interval = UpdateService.FirstCheckAfter;
        _updateTimer.Start();
    }

    private void UpdateTimer_Tick()
    {
        _ = AutomaticUpdateCheckAsync();
    }

    /// <summary>
    /// The automatic check: silent, and never takes the focus.  A newer version shows the tray menu's install item
    /// and, once per version, a tray notification.  A failure is logged and tried again in an hour.
    /// </summary>
    private async Task AutomaticUpdateCheckAsync()
    {
        if (_checkingForUpdates || _isClosing || !_settings.Updates.CheckAutomatically)
            return;

        _checkingForUpdates = true;
        _updateTimer.Stop();
        try
        {
            var result = await UpdateService.CheckAsync();
            if (_isClosing)
                return;

            if (result.Outcome == UpdateOutcome.Failed)
            {
                Log.Warning($"The automatic update check failed: {result.Error}");
                _updateTimer.Interval = UpdateService.RetryAfter;
            }
            else
            {
                UpdateService.Record(_settings.Updates, result, DateTime.UtcNow);
                var newer = UpdateService.NewerVersion(_settings.Updates, UpdateService.Client.Current);
                bool announce = newer != null && newer != _settings.Updates.NotifiedVersion;
                if (announce)
                    _settings.Updates.NotifiedVersion = newer!;
                SettingsManager.Save(_settings);
                ShowKnownUpdate();

                if (announce)
                {
                    _trayIcon?.ShowBalloonTip(
                        "Update available",
                        $"DVT Reminder {newer} is available. Right-click the icon and choose Install Update.",
                        BalloonIcon.Info);
                }
                _updateTimer.Interval = UpdateService.CheckEvery;
            }
        }
        catch (Exception ex)
        {
            App.ReportError("Unexpected error in the automatic update check", ex);
            _updateTimer.Interval = UpdateService.RetryAfter;
        }
        finally
        {
            _checkingForUpdates = false;
            if (!_isClosing && _settings.Updates.CheckAutomatically)
                _updateTimer.Start();
        }
    }

    /// <summary>Shows the tray menu's install item while a version found earlier is newer than this one.</summary>
    private void ShowKnownUpdate()
    {
        if (_installUpdateItem == null)
            return;

        var newer = UpdateService.NewerVersion(_settings.Updates, UpdateService.Client.Current);
        _installUpdateItem.Header = newer != null ? $"Install Update {newer}..." : string.Empty;
        _installUpdateItem.Visibility = newer != null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        // With one of the app's windows open, bring it forward rather than open another over it (issue 16)
        if (IsModalOpen)
        {
            if (_settingsWindow != null)
                _settingsWindow.Activate();
            else
                Activate();
            return;
        }

        _ = CheckForUpdatesAsync(null);
    }

    /// <summary>
    /// Check for Updates, Install Update and Settings' Check Now: always checks, and says what it found.  A newer
    /// version opens the update window; Install downloads and verifies it and starts the installer, which closes the
    /// app and starts the new version.  <paramref name="owner"/> is Settings when asked from there, else null.
    /// </summary>
    public async Task CheckForUpdatesAsync(Window? owner)
    {
        try
        {
            var result = await UpdateService.CheckAsync();
            if (_isClosing)
                return;

            if (result.Outcome != UpdateOutcome.Failed)
            {
                UpdateService.Record(_settings.Updates, result, DateTime.UtcNow);
                // Asked for, so it needs no notification later
                if (UpdateService.NewerVersion(_settings.Updates, UpdateService.Client.Current) is { } newer)
                    _settings.Updates.NotifiedVersion = newer;
                SettingsManager.Save(_settings);
                ShowKnownUpdate();
            }

            switch (result.Outcome)
            {
                case UpdateOutcome.Available:
                case UpdateOutcome.Required:
                    OfferUpdate(owner, result);
                    break;
                case UpdateOutcome.UpToDate:
                case UpdateOutcome.NoRelease:
                    ShowUpdateMessage(owner, $"You have the latest version of DVT Reminder ({UpdateService.Client.Current}).",
                        MessageBoxImage.Information);
                    break;
                default:
                    Log.Warning($"The update check failed: {result.Error}");
                    ShowUpdateMessage(owner, $"DVT Reminder couldn't check for updates.\n\n{UpdateService.Describe(result.Error)}",
                        MessageBoxImage.Warning);
                    break;
            }
        }
        catch (Exception ex)
        {
            App.ReportError("Unexpected error while checking for updates", ex);
        }

        // Show a reminder that came due while the update window or a message was open
        ShowPendingReminders();
    }

    /// <summary>The update window; on Install, the verified installer is started.</summary>
    private void OfferUpdate(Window? owner, UpdateCheckResult result)
    {
        var window = new UpdateWindow(UpdateService.Client, result.Info!, result.Outcome == UpdateOutcome.Required);
        if (owner != null)
        {
            window.Owner = owner;
        }
        else if (IsVisible)
        {
            window.Owner = this;
        }
        else
        {
            // From the tray with the reminder hidden: centred on the reminder's monitor, as Settings is
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.ShowInTaskbar = true;
            window.Loaded += (_, _) =>
            {
                try
                {
                    MonitorHelper.CenterWindowOnMonitor(window, _settings.TargetMonitorIndex);
                }
                catch (Exception ex)
                {
                    Log.Warning($"Couldn't position the update window on monitor {_settings.TargetMonitorIndex}", ex);
                }
            };
        }

        if (ShowModal(() => window.ShowDialog()) != true || window.InstallerPath is not { } installer)
            return;

        if (!UpdateService.StartInstaller(installer))
        {
            ShowUpdateMessage(owner, "The update was downloaded, but its installer couldn't be started. Details were saved to:\n" + Log.Folder,
                MessageBoxImage.Warning);
        }
    }

    /// <summary>A message about updates, in front of Settings when asked from there.</summary>
    private void ShowUpdateMessage(Window? owner, string text, MessageBoxImage image)
    {
        if (owner != null)
            ShowModal(() => MessageBox.Show(owner, text, "DVT Reminder Updates", MessageBoxButton.OK, image));
        else
            ShowMessage(text, "DVT Reminder Updates", image);
    }

    private void TrayIcon_DoubleClick(object sender, RoutedEventArgs e)
    {
        ShowReminderFromTray();
    }

    private void ShowNow_Click(object sender, RoutedEventArgs e)
    {
        ShowReminderFromTray();
    }

    /// <summary>
    /// Shows a reminder now, from the tray.  With one of the app's modal windows open, that window is brought
    /// forward instead, as the reminder would be disabled under it (issue 16).
    /// </summary>
    private void ShowReminderFromTray()
    {
        if (IsModalOpen)
        {
            if (_settingsWindow != null)
                _settingsWindow.Activate();
            else
                Activate();
            return;
        }

        ShowReminder(stealFocus: true);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }

    /// <summary>
    /// Stops the timers, removes the tray icon and ends the app.  Called by Exit on the tray menu, and by App when
    /// the installer or uninstaller sets the exit event (issue 15).
    /// </summary>
    public void ExitApplication()
    {
        if (_isClosing) return;

        _isClosing = true;
        _reminderTimer.Stop();
        _countdownTimer.Stop();
        _updateTimer.Stop();
        _trayIcon?.Dispose();
        Application.Current.Shutdown();
    }

    /// <summary>Tells the user this copy is already running, when a second copy is started (issue 15).</summary>
    public void ShowAlreadyRunning()
    {
        if (_isClosing) return;

        _trayIcon?.ShowBalloonTip(
            "DVT Reminder is already running",
            "Right-click the icon for Settings.",
            BalloonIcon.Info);
    }

    public void RefreshSettings()
    {
        _settings = SettingsManager.Load();
        _reminderTimer.Stop();
        _countdownTimer.Stop();
        StartTimers();
    }
}
