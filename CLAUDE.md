# DVT Reminder - project instructions

DVT Reminder is a Windows tray app that reminds people who sit for long periods to move, to lower the risk of deep
vein thrombosis.  It shows an exercise with a picture at an interval, at scheduled times, or both, on the monitor the
user chooses.  It keeps its settings in `%AppData%\DVTReminder\settings.json` and its log in
`%LocalAppData%\DVTReminder\logs`.

Read `Docs/Design/TDD_DVT_Reminder.md` before changing anything structural.  A `CLAUDE.local.md` beside this file,
where there is one, adds instructions for that computer.

## Constraints

- One copy per user session: the mutex in `App.InstanceName`, `AppMutex` in `DVTReminder.iss` and the installer's
  exit event share one name, and change together (TDD 4.1, 9.3).
- An automatic reminder (interval or scheduled) never takes the focus from what the user is doing (TDD 6.4).

## Repository layout

```
/
├─ DVT Reminder/              the application (.NET 8, WPF, x64)
│  ├─ DVTReminder.sln
│  ├─ DVTReminder.csproj      the version, the pictures built in as resources
│  ├─ DVTReminder.iss         Inno Setup installer script
│  ├─ App.xaml(.cs)           single instance, the show and exit events, unexpected-error handlers
│  ├─ app.manifest            per-monitor V2 DPI
│  ├─ Helpers/                ExerciseImages (male or female picture, file pictures loaded off the UI thread),
│  │                          Log, MonitorHelper (positioning in pixels through Win32), SettingsManager (settings
│  │                          file, defaults, the built-in exercises)
│  ├─ Models/                 AppSettings, Exercise, ScheduledAlarm
│  ├─ Updates/                UpdateClient (a copy of Vocabula's), UpdateService (address, public keys, check times)
│  ├─ Windows/                MainWindow (the reminder, the tray icon, the timers), SettingsWindow, EditAlarmWindow,
│  │                          EditExerciseWindow, ResetExercisesDialog, CliveDialog, UpdateWindow
│  └─ Images/                 exercise pictures (female/ the same names with a female figure), Clive 0-1, 1-2, 2-3
├─ Docs/                      changelog, IT deployment guide, Working with Git, the TDD in Design/, README pictures
│                             in images/, handover notes in Build_Progress/ (local only)
├─ tests/DVTReminder.Tests/   xUnit unit tests for logic that takes plain values (AppSettings, the update client
│                             and service)
└─ Releases/                  installers (untracked)
```

## Build

From the repository root:

```
dotnet build "DVT Reminder\DVTReminder.csproj" -warnaserror
```

Unit tests:

```
dotnet test "tests\DVTReminder.Tests\DVTReminder.Tests.csproj" -warnaserror
```

The build is clean: 0 warnings, 0 errors.  CI (the "Build and test" check) runs both with `-c Release`.  The tests
never read or write settings or the log.  There is no self-test: anything through the running app is checked on
screen.

Installer, for trying out only:

```
dotnet publish "DVT Reminder\DVTReminder.csproj" -c Release -r win-x64 --self-contained
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "DVT Reminder\DVTReminder.iss"
```

It writes `Releases\DVTReminderSetup-<version>.exe`.  The version is `<Version>` in `DVTReminder.csproj` and four lines
of `DVTReminder.iss` (TDD 9.4).  Releases are made with multifariousRelease, which sets the version, dates the
changelog heading, builds, signs, publishes and tags.  Keep new changelog entries under `## <next version> - unreleased`.

## Working rules for this project

- The app's only NuGet package is `Hardcodet.NotifyIcon.Wpf`; the test project has its own three (TDD 8.1).  Ask
  before adding another to either.
- Position windows with `SetWindowPos` in pixels through `MonitorHelper`, never with WPF `Left` and `Top` (TDD 6).
  The monitor list in Settings selects by `SelectedValue`, the monitor's index.
- Automatic reminders show with `ShowAndPositionWindow(stealFocus: false)`.  Never `AttachThreadInput` or
  `Topmost`.
- In `MainWindow`, open a modal window through `ShowModal` and a message through `ShowMessage`: a reminder that falls
  due while one is open is held and shown after (TDD 7.8).  Every other `MessageBox.Show` passes its owner window.
- A new picture in `Images\` gets a `<Resource>` line in `DVTReminder.csproj`, and a female copy of the same name in
  `Images\female\` for a built-in exercise.
- A new built-in exercise goes in `SettingsManager.GetDefaultExercises`, and raises `CurrentDefaultExercisesVersion`
  with its name in a list `AddNewDefaultExercises` adds, so existing users get it once.
- `Exercise.IncludeInInterval` false means the exercise only shows for a scheduled alarm (TDD 7.7).  Messages are
  drawn from shuffle bags: each shows once before any repeats (TDD 7.9).
- `Updates\UpdateClient.cs` is Vocabula's with only the namespace and usings changed: a fix to one belongs in both.
  A new update signing key is added to `UpdateConfig.PublicKeys` in a release before releases are signed with it,
  and the private key never enters the repository (TDD 7.11).
- A change a user would notice goes in `Docs\CHANGELOG_DVT_Reminder.md`, and a change to how it works in the TDD, in
  the same branch.

## Things that will catch you out

- A plain `dotnet build` at the repository root fails: there is no project there.  Name the project.
- Never test against the installed copy or the user's settings.  Copy `DVT Reminder\` to a scratch folder and point
  the copy's settings, log and mutex name somewhere else before running it.
- A program started by the test is allowed to take the foreground, so a reminder it shows takes focus when the
  installed app's wouldn't.  Start the copy through WMI (`Invoke-CimMethod Win32_Process Create`) to check focus.
- WPF can change `Width` and `Height` to follow a window shown at the wrong pixel size, so `MainWindow` sizes from
  `_designSize`, read once after `InitializeComponent` (TDD 6.2).
- The test project sets `IsTestingPlatformApplication` to false: without it, `dotnet test` on the .NET 10 SDK
  refuses an xunit.v3 project (TDD 8.1).
- Version 1.4.0 has no exit event, so the installer ends a 1.4.0 copy with `taskkill` (TDD 9.3).
- A settings file with a `DefaultExercisesVersion` below the current one gets the newer built-in exercises added at
  start-up.  Set it high in test settings to keep a test's own list.
