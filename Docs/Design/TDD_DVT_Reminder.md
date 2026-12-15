# DVT Reminder - Technical Design Document

**Platform:** Windows 10/11 (x64)

------

## 1. Overview

DVT Reminder is a Windows desktop application that displays periodic exercise reminders to help prevent Deep Vein Thrombosis during prolonged sitting. The app runs in the system tray and shows popup reminders at configurable intervals or scheduled times.

### 1.1 Key Requirements

- Display reminder popup at configurable intervals (default 30 minutes)
- Support scheduled alarms for specific times of day with day-of-week repeat
- Support combined mode (interval + scheduled alarms running together)
- Support multi-monitor setups with different DPI scaling
- Run in system tray when minimised
- Allow customisation of exercises with images
- Persist settings between sessions
- Cycle through exercises sequentially (interval mode) or show specific exercises (scheduled mode)
- Show reminders without stealing keyboard focus
- Allow exercises to be excluded from interval rotation (scheduled-only)
- Handle reminder clashes gracefully (double-booking)

------

## 2. Technology Stack

| Component        | Technology                            |
| ---------------- | ------------------------------------- |
| Framework        | .NET 8                                |
| UI               | WPF (Windows Presentation Foundation) |
| Language         | C# 12                                 |
| System Tray      | Hardcodet.NotifyIcon.Wpf (NuGet)      |
| Settings Storage | System.Text.Json                      |
| Installer        | Inno Setup                            |

------

## 3. Project Structure

```
DVT-Reminder\                        # Repository root
├── README.md
├── CONTRIBUTING.md
├── CLAUDE.md                        # Project instructions for Claude Code
├── LICENSE                          # MIT
├── .claude\settings.json            # The project's own allow list for Claude Code
├── .github\  .githooks\             # Designated Driver: forms, workflows, hooks
├── Docs\
│   ├── CHANGELOG_DVT_Reminder.md    # Version history
│   ├── DVT Reminder - IT Deployment Guide.md
│   ├── Working with Git.md
│   └── Design\
│       └── TDD_DVT_Reminder.md      # This document
│
├── DVT Reminder\                    # The application
│
└── tests\
    └── DVTReminder.Tests\           # xUnit unit tests for logic that takes plain values
```

```
DVT Reminder\
│
├── DVTReminder.sln              # Visual Studio solution file
├── DVTReminder.csproj           # Project file
├── DVTReminder.iss              # Inno Setup installer script
├── App.xaml                     # Application resources and styles
├── App.xaml.cs                  # Single instance: mutex, show and exit events; unexpected-error handlers
├── app.manifest                 # DPI awareness configuration
├── icon.ico                     # Application icon
├── DVTReminder.png              # Application screenshot/logo
│
├── Helpers/
│   ├── ExerciseImages.cs        # Picks the male or female picture for a built-in exercise
│   ├── Log.cs                   # Error log in %LocalAppData%\DVTReminder\logs
│   ├── MonitorHelper.cs         # Multi-monitor detection and window positioning
│   └── SettingsManager.cs       # JSON settings persistence and defaults
│
├── Images/
│   ├── ankle_circles.png        # Embedded exercise images
│   ├── arm_rolls.png
│   ├── calf_raises.png
│   ├── heel_toe_rocks.png
│   ├── knee_lifts.png
│   ├── leg_extensions.png
│   ├── marching_on_spot.png
│   ├── seated_ankle_pumps_circles.png
│   ├── seated_chest_openers.png
│   ├── seated_shoulder_rolls_stretch.png
│   ├── standing_calf_raise_stretch.png
│   ├── wrist_forearm_tension.png
│   ├── female/                  # The same 17 pictures with a female figure, same names
│   ├── neck_side_tilts.png
│   ├── seated_foot_pumps.png
│   ├── seated_torso_twists.png
│   ├── standing_hip_openers.png
│   ├── walk_around.png
│   ├── 0-1.png                  # Clive healthy state
│   ├── 1-2.png                  # Clive warning state
│   └── 2-3.png                  # Clive danger state
│
├── Models/
│   ├── AppSettings.cs           # Settings data model
│   ├── Exercise.cs              # Exercise data model
│   └── ScheduledAlarm.cs        # Scheduled alarm model with ReminderMode enum
│
├── Updates/
│   ├── UpdateClient.cs          # Asks the update server, downloads and verifies an installer (7.11)
│   └── UpdateService.cs         # The address, the public keys, the check times, the installer start
│
├── Windows/
│   ├── CliveDialog.xaml             # Clive reset confirmation dialog
│   ├── CliveDialog.xaml.cs
│   ├── EditAlarmWindow.xaml         # Scheduled alarm editor dialog
│   ├── EditAlarmWindow.xaml.cs
│   ├── EditExerciseWindow.xaml      # Exercise editor dialog
│   ├── EditExerciseWindow.xaml.cs
│   ├── MainWindow.xaml              # Reminder popup window
│   ├── MainWindow.xaml.cs
│   ├── ResetExercisesDialog.xaml    # Exercise reset options dialog
│   ├── ResetExercisesDialog.xaml.cs
│   ├── SettingsWindow.xaml          # Settings dialog (tabbed)
│   ├── SettingsWindow.xaml.cs
│   ├── UpdateWindow.xaml            # Offers a newer version, downloads and verifies it (7.11)
│   └── UpdateWindow.xaml.cs
│
└── bin\  obj\                   # Build output, not tracked
```

Installers and archives are build output and belong in an untracked `Releases\` folder at the repository root.

------

## 4. Architecture

### 4.1 Application Lifecycle

`App.xaml` sets `ShutdownMode="OnExplicitShutdown"`, so the app keeps running when the window is hidden.  `App.xaml.cs` creates `MainWindow` in `OnStartup`; there is no `StartupUri`.

**Single instance.**  `OnStartup` takes the named mutex `DVTReminder-7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53` (`App.InstanceName`, from the installer's AppId).  The names are per user session.

- A second copy sets the named event `<InstanceName>-Show` and quits without a window.  The running copy shows the balloon "DVT Reminder is already running".
- The installer and uninstaller set `<InstanceName>-Exit`.  The running copy calls `MainWindow.ExitApplication()`, the same as Exit on the tray menu: the timers stop, the tray icon is removed and the app ends.
- The mutex name is also in `AppMutex` and the `[Code]` section of `DVTReminder.iss`; the three must change together.

**Unexpected errors.**  `OnStartup` adds three handlers before anything else; each logs through `Log` (section 7.10):

| Handler | Where | What happens |
|---|---|---|
| `DispatcherUnhandledException` | The UI thread: timer ticks, clicks, start-up | Marked handled.  After start-up the app keeps running, and the first error in a session shows "Something went wrong in DVT Reminder.  It will keep running." with the log folder; later ones are only logged.  During start-up, before the window and tray icon exist, it shows "DVT Reminder couldn't start." and shuts down, so the mutex isn't held by a copy with no tray icon |
| `AppDomain.UnhandledException` | Any other thread | Logged; the process ends anyway |
| `TaskScheduler.UnobservedTaskException` | A faulted task nobody waited on | Logged as a warning and marked observed |

A `DispatcherTimer` whose `Tick` throws is never restarted, so `MainWindow` subscribes both timers through `RunTick`, which catches the error and passes it to `App.ReportError` (logged, and the same once-per-session message); the timer keeps running.  `App.ShowError` shows these messages, owned by the reminder window when it is visible so it can't open behind it.  `ShowReminder` and `ShowReminderForAlarm` catch their own errors, log them and use it too.

```
App.OnStartup
    │
    ├── Mutex held by another copy → set the Show event, quit
    │
    ├── Create the Show and Exit events and wait on them
    │
    ├── MainWindow constructor
    │       ├── Load settings from JSON
    │       ├── Check daily reset (Clive + fired alarms)
    │       ├── Get the tray icon (TrayIcon resource in MainWindow.xaml)
    │       ├── Create ReminderTimer and CountdownTimer
    │       └── Update Clive image
    │
    ├── MainWindow_Loaded
    │       ├── Hide to tray
    │       ├── Start timers based on ReminderMode
    │       └── Show startup balloon tip
    │
    └── CountdownTimer tick every 1 second
            │
            ├── Update countdown display (shows soonest reminder)
            ├── Update Clive image (every minute)
            │
            ├── [Interval Mode] ReminderTimer triggers ShowReminder()
            │       └── Held while one of the app's modal windows is open (see 7.8)
            │
            └── [Scheduled Mode] CheckScheduledAlarms()
                    │
                    └── If alarm time reached → ShowReminderForAlarm()
                            │
                            ├── Held while one of the app's modal windows is open (see 7.8)
                            ├── Load specific exercise for alarm
                            ├── Mark alarm as fired today
                            ├── Show window WITHOUT stealing focus
                            └── Centre on target monitor
```

### 4.2 Window Management

- **MainWindow**: The reminder popup. Hidden by default, shown when timer/alarm triggers.  Not topmost: it opens on top of other windows, then behaves as a normal window, so it never covers the app's own dialogs.
- **SettingsWindow**: Modal dialog with tabbed interface (General, Scheduled Alarms, Exercises).  Only one is open at a time: Settings from the tray while it is open brings it forward (`MainWindow._settingsWindow`).  Opened from the reminder, it is owned by the reminder and centred on it; opened from the tray with the reminder hidden, it has no owner and is centred on the reminder's monitor (`TargetMonitorIndex`).

Every message box has an owner (`MessageBox.Show(this, ...)`), so it can't open behind another window.  `MainWindow.ShowMessage` owns its message boxes by the reminder when it is showing.
- **EditExerciseWindow**: Modal dialog for adding/editing exercises.
- **EditAlarmWindow**: Modal dialog for adding/editing scheduled alarms.
- **ResetExercisesDialog**: Modal dialog for exercise reset options.
- **CliveDialog**: Modal dialog for confirming Clive reset after exercise.

### 4.3 System Tray Integration

Uses `Hardcodet.NotifyIcon.Wpf` NuGet package. Tray icon provides:

- Double-click: Show reminder immediately (with focus, through `Activate()`; clicking the tray lets the app take the foreground).  With one of the app's modal windows open, that window is brought forward instead.
- Right-click menu: Show Reminder Now, Settings, Check for Updates, Install Update (only while a newer version is known, section 7.11), Exit
- Balloon notifications: Confirmation when exercise dismissed, Clive reset, a newer version (once per version)

### 4.4 Reminder Modes

```csharp
public enum ReminderMode
{
    Interval,    // Fixed interval timer only
    Scheduled,   // Scheduled alarms only
    Both         // Both systems running simultaneously
}
```

------

## 5. Data Models

### 5.1 AppSettings

```csharp
public class AppSettings
{
    public int TargetMonitorIndex { get; set; } = 0;
    public int ReminderIntervalMinutes { get; set; } = 30;
    public int CurrentExerciseIndex { get; set; } = 0;
    public List<Exercise> Exercises { get; set; } = new();
    public int DefaultExercisesVersion { get; set; } = 0;           // Section 10
    public ExerciseFigure ExerciseFigure { get; set; } = ExerciseFigure.Male;   // Section 7.1

    // Clive the blood clot tracking
    public DateTime LastActivityReset { get; set; } = DateTime.Now;
    public DateTime LastStartDate { get; set; } = DateTime.Today;
    public int CliveIntervalMinutes { get; set; } = 90;

    // Reminder mode: Interval (default), Scheduled, or Both
    public ReminderMode ReminderMode { get; set; } = ReminderMode.Interval;
    public List<ScheduledAlarm> ScheduledAlarms { get; set; } = new();

    // Track which alarms have fired today (reset daily)
    public DateTime LastAlarmCheckDate { get; set; } = DateTime.Today;
    public List<Guid> FiredAlarmsToday { get; set; } = new();

    // The update check: CheckAutomatically, LastCheckUtc, AvailableVersion, NotifiedVersion (section 7.11)
    public UpdateSettings Updates { get; set; } = new();

    public static bool IsValidInterval(int minutes) { ... }
    public bool Normalise() { ... }
}
```

#### Interval limits

`ReminderIntervalMinutes` and `CliveIntervalMinutes` must be from 1 to 1440 minutes (`MinIntervalMinutes`, `MaxIntervalMinutes`).  `DispatcherTimer` throws on an interval below 0 or over `Int32.MaxValue` milliseconds (35,791 minutes), and the reminder timer is set from the settings when the app starts, so an out-of-range value would stop it starting.

- `SettingsManager.Load` calls `Normalise()`, which sets a value outside the limits back to its default (30 and 90).  The corrected value is written at the next save.
- Settings refuses a value outside the limits in either box.  With Fixed Interval off, the interval box is saved only if it is valid; otherwise the existing value is kept.

### 5.2 Exercise

```csharp
public class Exercise
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    
    /// <summary>
    /// When true, this exercise appears in the fixed interval rotation.
    /// When false, it only appears when assigned to a scheduled alarm.
    /// Default is true for backwards compatibility.
    /// </summary>
    public bool IncludeInInterval { get; set; } = true;
}
```

### 5.3 ScheduledAlarm

```csharp
[Flags]
public enum DaysOfWeek
{
    None = 0,
    Monday = 1, Tuesday = 2, Wednesday = 4, Thursday = 8,
    Friday = 16, Saturday = 32, Sunday = 64,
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

    public TimeSpan Time => new TimeSpan(Hour, Minute, 0);
    public bool ShouldFireOn(DayOfWeek day) { ... }
    public DateTime GetNextFiringTime(DateTime now) { ... }
    public ScheduledAlarm Clone() { ... }
}
```

### 5.4 Storage

Settings stored as JSON at: `%AppData%\DVTReminder\settings.json`.  `SettingsManager.Load` and `Save` never throw; both have overloads that take the folder, for testing.

**Writing.**  `Save` writes `settings.json.tmp`, flushes it to disk, then moves it over `settings.json` in one step, so a write cut short never leaves a partial file.  A sharing violation or denied access is retried 3 times, 100 ms apart.  On failure it returns false and the old file is left whole.  The saves from timer ticks and buttons in `MainWindow` ignore a failure, as the next save writes the same data; Settings tells the user and stays open.

**Reading.**  `Load` handles four cases:

| File | Result |
|---|---|
| Missing | Defaults, saved |
| Locked or unreadable after the retries | Defaults in memory only, and saving to that folder is refused until a later read succeeds, so a file that is only locked is never overwritten (`SettingsLoadProblem.Unreadable`) |
| Corrupt (bad JSON, empty, or `null`) | Renamed to `settings.corrupt-<yyyyMMdd-HHmmss>.json`, then defaults, saved (`SettingsLoadProblem.Corrupt`).  The app shows a message at start naming the backup.  If it can't be renamed, it is treated as unreadable |
| Valid | Loaded, then `Normalise()`: intervals outside the limits are reset, a null `Exercises` becomes the defaults, a null `ScheduledAlarms` or `FiredAlarmsToday` an empty list, and null entries are dropped |

A failed save, an unreadable file and a corrupt file are logged as warnings (section 7.10).

------

## 6. Multi-Monitor and DPI Handling

### 6.1 The Problem

WPF uses Device Independent Units (DIUs) at 96 DPI. WinForms `Screen.WorkingArea` returns physical pixels. Mixing these coordinate systems causes incorrect window positioning on multi-monitor setups with different DPI scaling.

### 6.2 The Solution

The `MonitorHelper.CenterWindowOnMonitor()` method:

1. Gets target monitor's working area in pixels (WinForms `Screen`)
2. Gets target monitor's DPI using `GetDpiForMonitor` Win32 API
3. Converts window size from DIPs to pixels using target monitor's DPI.  It uses the window's designed size: the `designSize` argument where given, otherwise `Width` and `Height`.  WPF changes `Width` and `Height` to follow the window's pixel size, which may be wrong, so the reminder records its size from `MainWindow.xaml` when it is created (`MainWindow._designSize`) and passes it.  Settings is created each time it opens, so its `Width` and `Height` are as designed.
4. Calculates centre position in pixels
5. Positions window using `SetWindowPos` Win32 API (bypasses WPF coordinate conversion), with `SWP_NOSIZE`, so a change of scaling between monitors is handled by Windows and WPF as usual
6. Sets the window's size and position again with `SetWindowPos`, in pixels for the target monitor.  Windows doesn't always tell a hidden window about a scaling change (docking, sleep, remote desktop), which can leave the window at the wrong pixel size, too small for its content (issue 5).
7. Logs a warning if the window isn't on the target monitor afterwards (`MonitorFromWindow`)

The reminder and Settings (when opened from the tray with the reminder hidden) are positioned this way.

### 6.3 Key Win32 APIs Used

| API                | Purpose                                         |
| ------------------ | ----------------------------------------------- |
| `MonitorFromPoint` | Get monitor handle from screen coordinates      |
| `MonitorFromWindow` | Check which monitor a window ended up on       |
| `GetDpiForMonitor` | Get effective DPI for specific monitor          |
| `SetWindowPos`     | Position window using pixel coordinates         |

### 6.4 Non-Focus Window Display

Interval reminders and scheduled alarms are shown without stealing keyboard focus.  `ShowAndPositionWindow(stealFocus: false)` sets `ShowActivated = false` before `Show()`, then:

```csharp
// SetWindowPos flags
private const uint SWP_NOACTIVATE = 0x0010;
private const uint SWP_SHOWWINDOW = 0x0040;

// Bring to top without activating
SetWindowPos(handle, HWND_TOPMOST, 0, 0, 0, 0, 
    SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOMOVE | SWP_NOSIZE);
// Then remove topmost
SetWindowPos(handle, HWND_NOTOPMOST, 0, 0, 0, 0, 
    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);
```

Only the tray's Show Now and double-click take focus, with `Activate()`.  The app doesn't use `AttachThreadInput` to force the foreground: it ties the app's input to the program in front, and can hang both if that program stops responding.

### 6.5 DPI Awareness Manifest

```xml
<dpiAware xmlns="...">true/PM</dpiAware>
<dpiAwareness xmlns="...">PerMonitorV2, PerMonitor</dpiAwareness>
```

------

## 7. Key Implementation Details

### 7.1 Image Loading

Exercise images can be:

- **Embedded resources**: `pack://application:,,,/Images/filename.png`
- **File paths**: Absolute paths for user-added images
- **Recommended size**: 900 × 400 pixels (landscape) for high-DPI support

```csharp
var imagePath = ExerciseImages.Resolve(exercise.ImagePath, _settings.ExerciseFigure)!;
if (imagePath.StartsWith("pack://"))
    ExerciseImage.Source = ExerciseImages.LoadResource(imagePath);   // built in: loaded now
else
    LoadCustomPicture(loadId, exercise.Name, imagePath);              // a file: off the UI thread
```

**Pictures from a file** are loaded off the UI thread by `ExerciseImages.LoadFileAsync`, so a slow or unavailable network drive can't block the app.  The reminder is shown at once without the picture, and the picture is added when it has loaded.  A missing file, or one that takes longer than `ExerciseImages.FileLoadTimeout` (5 seconds), is logged as a warning and not shown.  A counter (`_imageLoadId` in the reminder, `_previewLoadId` in the editor) stops a picture that finishes late replacing a newer one.  The exercise editor's preview loads the same way.

**Male or female figure.**  Settings, General, "Exercise Pictures" offers "Show the exercises done by:" A man or A woman (`AppSettings.ExerciseFigure`, `Male` by default; a file saved before 1.4.1 reads as `Male`, and an undefined value is set back to `Male` by `Normalise()`).  The picture is chosen when it is shown, and stored paths never change:

- `ExerciseImages.Resolve(imagePath, figure)`: with `Female`, a built-in path `pack://application:,,,/Images/<name>` becomes `.../Images/female/<name>` when that resource is built into the app; anything else (`Male`, a file path, a null, a name with no female picture) is returned unchanged.  The resource names are read once from `DVTReminder.g.resources`.
- The reminder (`MainWindow.LoadExerciseIntoUI`) and the exercise editor's preview call it.  The editor gets the figure shown in the drop-down, saved or not, from `SettingsWindow`.
- A built-in picture added later needs a female version of the same name in `Images\female\`, or the male picture is shown for both.

### 7.2 Timer Architecture

- `DispatcherTimer` (_countdownTimer) with 1-second interval for UI updates and alarm checking
- `DispatcherTimer` (_reminderTimer) for interval-based reminders
- Stores `_nextReminderTime` (interval) and `_nextScheduledAlarmTime` separately
- Countdown display shows whichever is sooner

### 7.3 Scheduled Alarm Sorting (Apple-style)

Alarms sort by **next firing time**, not displayed time:

```csharp
public DateTime GetNextFiringTime(DateTime now)
{
    // Check today first (if time hasn't passed)
    if (ShouldFireOn(today) && alarmTime > currentTime)
        return now.Date.Add(alarmTime);
    
    // Check next 7 days
    for (int i = 1; i <= 7; i++)
    {
        var checkDate = now.Date.AddDays(i);
        if (ShouldFireOn(checkDate.DayOfWeek))
            return checkDate.Add(alarmTime);
    }
    return DateTime.MaxValue;
}
```

### 7.4 Clive the Blood Clot

Visual risk indicator with configurable intervals:

```csharp
var interval = _settings.CliveIntervalMinutes; // default 90
if (elapsed.TotalMinutes < interval)
    imageName = "0-1.png";      // Healthy
else if (elapsed.TotalMinutes < interval * 2)
    imageName = "1-2.png";      // Warning
else
    imageName = "2-3.png";      // Danger
```

### 7.5 Settings Window Monitor Selection

Uses `SelectedValue` (not `SelectedIndex`) to correctly persist monitor selection:

```csharp
// Save
_settings.TargetMonitorIndex = (int)(MonitorComboBox.SelectedValue ?? 0);

// Load
MonitorComboBox.SelectedValue = _settings.TargetMonitorIndex;
```

### 7.6 Default Exercises Reset

`SettingsManager.GetDefaultExercises()` provides the built-in exercise list for:
- Initial settings creation
- Adding newer built-in exercises once to existing settings (section 10)
- Restoring missing defaults
- Full reset to defaults

### 7.7 Scheduled-Only Exercises

Exercises can be excluded from interval rotation:

```csharp
// In GetNextIntervalExercise()
var includedCount = _settings.Exercises.Count(e => e.IncludeInInterval);
if (includedCount == 0)
    return null;  // Show generic message instead

// Skip exercises with IncludeInInterval = false
if (_settings.Exercises[index].IncludeInInterval)
{
    // Use this exercise
}
```

Visual indicator (⏰) shown in exercise list via `ExerciseViewModel`:
```csharp
public string ScheduledOnlyIndicator => IncludeInInterval ? "" : "⏰";
```

### 7.8 Double-Booking Handling

When scheduled alarms and interval reminders clash, or come due while one of the app's modal windows is open:

```csharp
// Track state
private bool _hasPendingIntervalReminder;
private bool _isShowingScheduledAlarm;
private ScheduledAlarm? _pendingScheduledAlarm;
private int _modalDepth;                       // Settings, the Clive question, message boxes
private bool IsModalOpen => _modalDepth > 0;

// In ReminderTimer_Tick - queue if a scheduled alarm is showing, or a modal window is open
if (_isShowingScheduledAlarm || IsModalOpen)
{
    _hasPendingIntervalReminder = true;
    return;
}

// In CheckScheduledAlarms - queue if a modal window is open
if (IsModalOpen)
{
    _pendingScheduledAlarm = alarm;
}

// After ImMoving_Click, Clive_Click, Settings_Click and the start-up message
ShowPendingReminders();   // scheduled first, then interval
```

A modal window disables the reminder window (Settings and the Clive question are owned by it), so a reminder shown while one is open can't be clicked.  Every modal window the reminder opens goes through `ShowModal`, which counts it in `_modalDepth`; message boxes go through `ShowMessage`, which also uses it.  `ShowPendingReminders` shows the held reminder when the last one closes, with a double-booked message only when a reminder is already on screen.

### 7.9 Shuffle Bag Randomisation

Messages use shuffle bag approach - each shown once before repeats:

```csharp
private List<int> _cliveMessageBag = new();

private string GetRandomCliveMessage()
{
    if (_cliveMessageBag.Count == 0)
    {
        // Refill and shuffle
        _cliveMessageBag = Enumerable.Range(0, CliveMessages.Length).ToList();
        ShuffleList(_cliveMessageBag);
    }
    
    int index = _cliveMessageBag[0];
    _cliveMessageBag.RemoveAt(0);
    return CliveMessages[index];
}

// Fisher-Yates shuffle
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
```

### 7.10 Error Log

`Helpers\Log.cs` writes `%LocalAppData%\DVTReminder\logs\DVTReminder-<yyyyMMdd>.log`, one file a day (`Log.Folder`).

- **Entries.**  `Info`, `Warning` and `Error`: the time, the level, the app and Windows versions, a message and any exception with its stack.  The app logs "Started", the unexpected errors (section 4.1), the reminder failures, the exercise picture and positioning failures, and the settings problems (section 5.4).  Clive's picture is not logged, as it is loaded every minute.
- **Limits.**  Files older than 14 days are deleted at the first entry of each run (`KeepDays`).  A day's file stops at 1 MB with a closing line, so a fault that repeats can't fill the disk (`MaxFileBytes`).
- **Personal data.**  `C:\Users\<name>\` in any message or stack is written as `C:\Users\<user>\`.  Exercise names and picture paths are logged; settings contents are not.
- **Never throws.**  A log that can't be written is skipped.  `Log.Write` takes the folder, for testing.

### 7.11 Updates

DVT Reminder asks multifarious.filkin.com for the latest release and installs it when the user chooses.  `Updates\UpdateClient.cs` is a copy of Vocabula's, with only the namespace and the usings changed; a fix to one belongs in both.

- **The question.**  `GET https://multifarious.filkin.com/wp-json/multifarious-updates/v1/products/dvt-reminder/latest?channel=stable&current=<version>`, with the User-Agent `DVTReminder/<version>`.  The answer is the release multifariousRelease published: version, date, size, SHA-256, signature, key ID, download address and notes.  Nothing else is sent.
- **The signature.**  multifariousRelease signs `multifarious-update-v1\n<slug>\n<version>\n<releaseChannel>\n<sha256>\n<size>` with ECDSA P-256 and SHA-256 (DER, Base64).  The app knows the public keys in `UpdateConfig.PublicKeys`, by key ID (`dvt-2026-1`).  An answer signed with an unknown key, or whose signature, product, channel or version doesn't match, is refused.  A new key is added to the list in a release before releases are signed with it.  The private key is never in the repository.
- **The download.**  Only from the endpoint's own host, over HTTPS.  It goes to `%TEMP%\DVTReminder\Updates\DVTReminderSetup-<version>.exe` (the server's file name isn't signed, so it isn't used), and is kept only if its size and SHA-256 match the signed ones; otherwise it is deleted.  The folder is emptied at each start.
- **Automatic check.**  On by default (`Updates.CheckAutomatically`; Settings, General, "Check for updates automatically").  A minute after start-up, then every 24 hours; after a failed check, again in an hour.  A failure is logged and nothing is shown.  A newer version is saved in `Updates.AvailableVersion`, shows "Install Update <version>..." in the tray menu, also after a restart, and a tray notification once per version (`Updates.NotifiedVersion`).  Nothing takes the focus (6.4).
- **Check when asked.**  "Check for Updates..." in the tray menu, "Install Update", and "Check Now" in Settings always check and say what they found, through `ShowModal` and `ShowMessage` (7.8).  From Settings, the messages and the update window open in front of Settings.
- **Installing.**  `UpdateWindow` shows the version, its date and the notes (Markdown heading and bold marks taken out), and Install downloads with a progress bar and verifies.  The app then starts the installer with `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`.  Setup closes the app, installs and starts the new version (9.3), keeping the settings.  A release marked as required (the current version below the release's `minimumVersion`) says so in the window's heading; the user can still choose Later.
- **Older versions.**  1.4.0 and earlier have no update check.  Users of those install 1.4.1 or later by hand once.

------

## 8. Dependencies

### 8.1 NuGet Packages

| Package                  | Version | Purpose                   |
| ------------------------ | ------- | ------------------------- |
| Hardcodet.NotifyIcon.Wpf | 1.1.0   | System tray functionality |

The test project, `tests\DVTReminder.Tests`, has its own packages, which never ship with the app:

| Package                   | Version | Purpose                              |
| ------------------------- | ------- | ------------------------------------ |
| Microsoft.NET.Test.Sdk    | 18.12.0 | Test host for `dotnet test`          |
| xunit.v3                  | 4.0.3   | Test framework                       |
| xunit.runner.visualstudio | 4.0.1   | Runs the tests through `dotnet test` |

xunit.v3 makes a test project a Microsoft Testing Platform app, which the classic `dotnet test` refuses on the .NET 10 SDK.  The project sets `IsTestingPlatformApplication` to false, so the same command runs the tests on the .NET 8 and 10 SDKs.

### 8.2 Framework References

```xml
<UseWPF>true</UseWPF>
<UseWindowsForms>true</UseWindowsForms>  <!-- For Screen.AllScreens in MonitorHelper -->
<NoWarn>$(NoWarn);WFAC010</NoWarn>
```

`UseWindowsForms` turns on the WinForms analyser, whose WFAC010 asks for the high DPI settings to be removed from `app.manifest`.  That advice is for WinForms apps.  This app is WPF and needs the per-monitor DPI settings in the manifest (6.5), so WFAC010 is turned off.

------

## 9. Build and Publish

### 9.1 Debug Build

From the repository root:

```powershell
dotnet build "DVT Reminder\DVTReminder.csproj" -warnaserror
```

### 9.2 Release Publish (Self-Contained)

```powershell
dotnet publish "DVT Reminder\DVTReminder.csproj" -c Release -r win-x64 --self-contained
```

Output: `DVT Reminder\bin\Release\net8.0-windows\win-x64\publish\`

### 9.3 Installer Build

1. Run the publish command above
2. Compile `DVT Reminder\DVTReminder.iss` with Inno Setup: `& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "DVT Reminder\DVTReminder.iss"`
3. Output: `Releases\DVTReminderSetup-<version>.exe` at the repository root (untracked)

Building by hand is for trying out only.

**Closing the running app.**  Setup and uninstall close a running copy before they touch the program files:

1. Set the app's exit event and wait up to 5 seconds for its mutex to go.
2. Run `taskkill /F /IM DVTReminder.exe` for any copy left: 1.4.0 has no exit event, and a copy may not respond.

Inno Setup calls `InitializeSetup` before it checks `AppMutex`, so setup closes the app there; `AppMutex` then stops setup going ahead if a copy is still running (a silent install ends with exit code 1).  If setup closed a running copy, it starts the new one when it finishes, also in a silent install.  If setup stops without installing, `DeinitializeSetup` starts the old copy again from the previous install folder.

An interactive uninstall asks whether to remove the settings (`%AppData%\DVTReminder`), with No as the default.  A silent uninstall keeps them.  `[UninstallDelete]` removes the install folder if it is empty: without it, an uninstall that closed the running app left the empty folder behind.

### 9.4 Releases

Releases are made with multifariousRelease.  It sets the version, dates the changelog heading, builds and signs the installer, publishes it to multifarious.filkin.com and GitHub, and tags the commit.

- The version is on five lines: `<Version>` in `DVTReminder.csproj`, and `AppVersion`, `AppVerName`, `VersionInfoVersion` and `OutputBaseFilename` in `DVTReminder.iss`.  multifariousRelease sets all five; never change them by hand.
- Changes for the next version go in `Docs\CHANGELOG_DVT_Reminder.md` under a heading `## <version> - unreleased`, which multifariousRelease finds and dates.
- There is no tag-triggered release workflow (`releaseWorkflow` is off in `.github\designated-driver.json`): multifariousRelease makes the GitHub release itself.

### 9.5 Unit Tests

From the repository root:

```powershell
dotnet test "tests\DVTReminder.Tests\DVTReminder.Tests.csproj" -warnaserror
```

The tests cover logic that takes plain values, such as `AppSettings.IsValidInterval` and `AppSettings.Normalise`, and the update client and service (7.11), whose checks answer through a stand-in HTTP handler and sign with a test key made for each run.  They never read or write the settings file or the log.  CI runs them with `-c Release` after the build, in the "Unit tests" step of `.github\workflows\ci.yml`, and skips them when the build is skipped.  Anything through the running app is checked on screen.

------

## 10. Default Exercises

| Name                        | Description                                                  |
| --------------------------- | ------------------------------------------------------------ |
| Ankle Circles               | Rotate each ankle 10 times clockwise, then anti-clockwise. Repeat 3 times. |
| Calf Raises                 | Rise onto toes 10 times, hold 2 seconds each. Repeat 3 times. |
| Arm Circles and Shoulder Rolls | Extend arms out, make slow circles forwards and backwards, then shoulder rolls. 10-15 reps each direction. |
| Knee Lifts                  | Lift each knee towards chest alternately. 10 lifts per leg, repeat 3 times. |
| Seated Torso Twists         | Sit upright, gently rotate upper body left then right. 10-15 twists each side. |
| Walk Around                 | Walk around for 2-3 minutes. Use stairs if available.        |
| Neck Side Tilts             | Tilt head towards each shoulder, keeping face forward. 5-10 tilts each side, repeat 2-3 times. |
| Leg Extensions              | Extend each leg straight, hold 5 seconds. 10 times per leg, repeat 3 times. |
| Heel-Toe Rocks              | Rock from heels to toes 15 times. Repeat 3 times.            |
| Standing Hip Openers        | Move one leg outward in a small arc, back to centre. 10 reps per leg, repeat 3 times. |
| Seated Foot Pumps           | Lift toes with heels down, then heels with toes down. 20-30 pumps, repeat 3 times. |
| Marching on the Spot        | Alternately lift knees as if marching, swing arms naturally. 1-2 minutes. |
| Seated Ankle Pumps and Circles | Point toes up and down 15 times, then circle each ankle 10 times each way. |
| Seated Chest Openers        | Clasp hands behind and squeeze shoulder blades for 5 seconds, then open arms wide for 5 seconds. Repeat 5 times. |
| Seated Shoulder Rolls and Neck Stretch | Roll shoulders backwards 10 times, then tilt head towards each shoulder with a hand on the head, 15 seconds each side. |
| Standing Calf Raises and Stretch | Rise onto toes 15 times holding a chair, then stretch each calf with the heel down for 20 seconds. |
| Wrist and Forearm Stretch   | Arm out, palm down: bend the wrist up for 15 seconds, then down for 15 seconds. Each arm. |

The last five were added in 1.4.1.  The pictures are 1120 × 480 PNGs in `Images\`, named as in each exercise's `ImagePath`; a picture is replaced under the same name, since that path is also stored in every user's `settings.json`.  Each has a female version under the same name in `Images\female\` (section 7.1).

**Adding built-in exercises.**  Settings record the version of the built-in list they have had (`AppSettings.DefaultExercisesVersion`; `SettingsManager.CurrentDefaultExercisesVersion` is 2).  `Load` calls `AddNewDefaultExercises`, which adds the exercises newer than that version once, by name, and records the current version, so an exercise deleted afterwards stays deleted.  A file saved before 1.4.1 has no version and reads as 0.  To add more exercises later: add them to `GetDefaultExercises()`, list their names for the next version and raise `CurrentDefaultExercisesVersion`.

------

## 11. Known Limitations

- Monitor indices may change if display configuration changes
- No localisation support (English only)
- No sound/audio alerts
- No snooze functionality
- Scheduled alarms limited to 5-minute increments in UI

------

## 12. Future Considerations

### 12.1 Practical Enhancements

- Snooze button
- Statistics/tracking
- Audio alerts
- Do Not Disturb scheduling
- Multiple exercise sets/profiles

### 12.2 Technical Improvements

- Localisation framework

------

## 13. File Checksums (for verification)

To be populated after final build.

------

## 14. Context for AI Assistants

The layout, the build commands, the working rules and the things that catch you out are in `CLAUDE.md` at the
repository root.
