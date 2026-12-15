# DVT-Reminder

A Windows tray application that reminds you to get up and move, to lower the risk of Deep Vein Thrombosis during long spells at a desk.

## What it does

- Shows an exercise reminder at a fixed interval (30 minutes by default), at scheduled times of day, or both.
- Scheduled alarms repeat on chosen days and each can show a specific exercise.  An exercise can be set as scheduled-only, which suits non-exercise reminders such as medication.
- Comes with 12 exercises, each with a picture.  You can add, edit, reorder and duplicate exercises, use your own images (900 × 400 pixels recommended), and restore the defaults.
- Clive the blood clot shows how long it has been since you last moved: healthy, warning, then danger, every 90 minutes by default.
- Reminders appear on the monitor you choose, with correct positioning across monitors with different scaling, and don't take keyboard focus from what you are typing.
- When an interval reminder and a scheduled alarm fall at the same time, both are shown, the scheduled one first.

Settings are kept in `%AppData%\DVTReminder\settings.json`.

## Requirements

- To run it: Windows 10 or 11, x64.  The installer is self-contained, so no .NET runtime is needed.
- To build it: the .NET 8 SDK, and Inno Setup to build the installer.

## Running it

Run `DVTReminderSetup-<version>.exe`.  It installs per user to `%LocalAppData%\Programs\DVTReminder`, with no admin rights, and can add a desktop shortcut and start with Windows.  The app then runs in the system tray: double-click the icon to show a reminder now, or right-click for Settings, Show Now and Exit.

Silent install switches and exit codes for IT deployment are in `Docs\DVT Reminder - IT Deployment Guide.md`.

To build and run from source:

```powershell
dotnet build "DVT Reminder\DVTReminder.csproj"
dotnet run --project "DVT Reminder\DVTReminder.csproj"
```

To build the installer, publish self-contained, then compile `DVT Reminder\DVTReminder.iss` with Inno Setup.  The installer is written to `Releases\`:

```powershell
dotnet publish "DVT Reminder\DVTReminder.csproj" -c Release -r win-x64 --self-contained
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "DVT Reminder\DVTReminder.iss"
```

That is for trying out only.  Releases are made with multifariousRelease, which sets the version and builds, signs and publishes the installer.

## Layout

- `DVT Reminder\` - the WPF application (.NET 8): `Windows\` for the reminder, settings and editor windows, `Models\` for settings, exercises and alarms, `Helpers\` for monitor positioning and settings storage, `Images\` for the built-in exercise and Clive pictures, and the Inno Setup script.
- `Docs\` - the changelog, the IT deployment guide and `Working with Git.md`, with the design document in `Design\TDD_DVT_Reminder.md`.
- `.github\` - issue forms, the pull request template and the workflows.
- `.githooks\` - the local `commit-msg` and `pre-push` hooks.

## Working on it

How changes get in, and the commands for each step: `CONTRIBUTING.md` and `Docs\Working with Git.md`.
