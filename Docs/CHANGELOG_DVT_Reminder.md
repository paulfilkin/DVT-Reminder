# DVT Reminder Changelog

## 1.5.0 - 15 December 2026

### Added

- **Five new exercises** - Seated Ankle Pumps and Circles, Seated Chest Openers, Seated Shoulder Rolls and Neck Stretch, Standing Calf Raises and Stretch, and Wrist and Forearm Stretch.  They are added to your exercises once, the first time 1.5.0 starts; if you delete one afterwards, it stays deleted.
- **Updates from the app** - DVT Reminder checks for a newer version a minute after it starts and once a day.  A newer version is offered in the tray menu, with one notification; it shows what's new, and Install downloads it, checks it is genuine, and updates and restarts the app, keeping your settings.  Check for Updates in the tray menu, or Check Now in Settings, General, checks at once.  Untick "Check for updates automatically" there to stop the daily check.  Versions before 1.5.0 have no update check, so 1.5.0 is installed by hand.
- **Choose who does the exercises** - Settings, General has "Show the exercises done by:" A man or A woman, for the pictures of the built-in exercises.  Pictures you chose for your own exercises don't change.  A man is shown until you change it.

### Changed

- **New pictures for all the built-in exercises** - Clearer pictures in one style, shaped to fill the reminder.

### Fixed

- **An interval out of range no longer stops the app starting** - The reminder and Clive intervals are limited to 1 to 1440 minutes.  Settings refuses a value outside that range, and a value already saved outside it is set back to its default when the app starts.
- **Settings are saved safely** - A failed save no longer ends the app, and a save cut short no longer leaves a broken file.  A settings file that another program has open is never replaced with the defaults.  A broken settings file is kept as a backup, and the app says so when it starts with the defaults.  If Settings can't save, it says so and stays open.
- **Only one copy runs, and uninstalling closes it** - Starting DVT Reminder again no longer starts a second copy; the running one says it is already running.  Setup and uninstall close the running copy first, so nothing is left behind, and setup starts the new version again when it closed one.  Uninstalling asks whether to remove your settings too; a silent uninstall keeps them.
- **An unexpected error no longer closes the app without a word** - The error is written to a log in `%LocalAppData%\DVTReminder\logs`, the app tells you once, in plain words, where the details are, and it keeps running.  If the error happens while the app is starting, it says it couldn't start.
- **The reminder no longer opens frozen over Settings** - A reminder that comes due while Settings, the Clive question or a message from the app is open waits until it closes.  Settings opens only once, on the monitor chosen for reminders, and messages open in front of their window, not behind the reminder.  Scheduled reminders no longer take keyboard focus, and the reminder is no longer kept above every other window.  A picture you chose on a slow or unavailable network drive no longer holds up the reminder: it is added when it has loaded, or left out after 5 seconds.
- **The reminder is always its full size** - The reminder is sized for the scaling of the monitor it opens on each time it appears, so it can no longer open too small, with its content cut off, after a change of scaling.  The Settings button on the reminder no longer reads "Setting".

## 1.4.0 - January 2026

### New Features

#### Scheduled-Only Exercises
- **Exclude exercises from interval rotation** - New "Include in fixed interval rotation" checkbox in the exercise editor
- Exercises with this unchecked only appear when assigned to a scheduled alarm
- Perfect for non-exercise reminders like medication, appointments, or custom alerts
- Visual indicator (⏰) shown next to scheduled-only exercises in the list

#### Double-Booking Handling
- **Graceful handling of reminder clashes** - When a scheduled alarm and interval reminder occur at the same time, both are shown
- Scheduled reminder takes priority and appears first
- After dismissing, a friendly "double-booked" message appears before the interval reminder
- 10 different randomised messages to keep it interesting

#### Improved Randomisation
- **Shuffle bag system** - All Clive messages and double-booked messages now use a shuffle bag approach
- Each message is shown once before any repeats
- Guarantees variety across all 20 Clive messages and 10 double-booked messages

### New Exercises
Six new exercises added to the default set (now 12 total):
- **Arm Circles and Shoulder Rolls** - Upper body circulation
- **Seated Torso Twists** - Core mobility while seated
- **Neck Side Tilts** - Gentle neck stretches
- **Standing Hip Openers** - Lower body mobility
- **Seated Foot Pumps** - Calf pump activation while seated
- **Marching on the Spot** - Light cardio movement

### Technical Changes
- Added `IncludeInInterval` property to `Exercise` model (default: true)
- Added `_isDialogOpen` flag to prevent alarm conflicts during Clive dialogs
- Added `_pendingScheduledAlarm` for queuing alarms that fire during dialogs
- Shuffle bag implementation using Fisher-Yates algorithm
- Improved scheduled alarm reliability with synchronous window display

### Files Modified
- `Models/Exercise.cs` - Added `IncludeInInterval` property
- `Helpers/SettingsManager.cs` - Updated with 12 default exercises
- `Windows/EditExerciseWindow.xaml` - Added interval inclusion checkbox
- `Windows/EditExerciseWindow.xaml.cs` - Handles new property
- `Windows/SettingsWindow.xaml` - Shows scheduled-only indicator
- `Windows/SettingsWindow.xaml.cs` - Updated `ExerciseViewModel`
- `Windows/MainWindow.xaml.cs` - Shuffle bags, double-booking, scheduled-only logic

### New Images
- `arm_rolls.png`
- `seated_torso_twists.png`
- `neck_side_tilts.png`
- `standing_hip_openers.png`
- `seated_foot_pumps.png`
- `marching_on_spot.png`

---

## 1.3.0 - January 2026

### New Features

#### Scheduled Alarms
- **New scheduled alarm system** - Set reminders for specific times of day, similar to Apple's Clock app
- Configure which days each alarm repeats (weekdays, weekends, specific days, or every day)
- Each alarm can trigger a specific exercise of your choice
- Alarms automatically sort by next firing time (Apple-style dynamic sorting)
- Enable/disable individual alarms with checkboxes
- Duplicate alarms for quick creation of similar schedules

#### Combined Reminder Modes
- **Use both modes together** - Fixed interval AND scheduled alarms can now run simultaneously
- Changed from radio buttons to checkboxes for mode selection
- Ideal for regular breaks plus specific exercise times

#### Exercise Management
- **Reorder exercises** - Use up/down arrows to arrange exercises in your preferred order
- **Duplicate exercises** - Copy an existing exercise as a starting point for a new one
- **Reset to defaults** - Two options:
  - Restore missing default exercises (keeps your custom exercises)
  - Reset all to defaults (replaces everything with built-in exercises)

#### Clive Settings
- **Configurable warning intervals** - Set how long before Clive's appearance changes
- Default remains 90 minutes per warning level (Healthy → Warning → Danger)

### Improvements

#### User Experience
- **Reminders no longer steal keyboard focus** - Continue typing while the reminder appears; interact with it when you're ready
- Manual "Show Now" from tray menu still brings the window to focus as expected

#### Settings Window Redesign
- **New tabbed interface** with three tabs:
  - General (display, reminder mode, Clive settings)
  - Scheduled Alarms (alarm list and management)
  - Exercises (exercise list and management)
- Cleaner alarm and exercise list layouts
- Improved button sizing and spacing

#### Edit Exercise Window
- Added recommended image size hint (900 × 400 pixels) for custom exercise images
- Two-line description preview in exercise list

### Technical Changes
- New `ScheduledAlarm` model with `DaysOfWeek` flags enum
- New `ReminderMode.Both` option for combined modes
- `GetNextFiringTime()` method for Apple-style alarm sorting
- Win32 `SetWindowPos` API with `SWP_NOACTIVATE` flag for non-intrusive reminders
- Separated interval timer and scheduled alarm tracking

### Files Added
- `Models/ScheduledAlarm.cs`
- `Windows/EditAlarmWindow.xaml`
- `Windows/EditAlarmWindow.xaml.cs`
- `Windows/ResetExercisesDialog.xaml`
- `Windows/ResetExercisesDialog.xaml.cs`

### Files Modified
- `Models/AppSettings.cs` - Added alarm list, reminder mode, Clive interval
- `Helpers/SettingsManager.cs` - Added `GetDefaultExercises()` method
- `Windows/SettingsWindow.xaml` - Complete redesign with tabs
- `Windows/SettingsWindow.xaml.cs` - Alarm and exercise management logic
- `Windows/MainWindow.xaml.cs` - Scheduled alarm checking, no-focus display
- `Windows/EditExerciseWindow.xaml` - Image size hint

---

## 1.2.1 - January 2026
- Clive the blood clot visual risk indicator
- Daily reset functionality
- Bug fixes and improvements

## 1.2.0 - January 2026
- Multi-monitor DPI support improvements
- Win32 API window positioning

## 1.1.0 - January 2026
- Exercise image support
- Custom exercise management

## 1.0.0 - January 2026
- Initial release
- System tray integration
- Configurable reminder intervals
- Six built-in exercises
