<p align="center">
  <img src="Docs/images/clive.png" width="200" alt="Clive the blood clot, a worried red blob holding a sign that says HELP!">
</p>

<h1 align="center">DVT Reminder</h1>

<p align="center">
  <strong>Get up, move, and keep Clive the blood clot away.</strong>
</p>

<p align="center">
  A Windows tray app that reminds you to move during long spells at a desk,<br>
  to lower the risk of Deep Vein Thrombosis.
</p>

<p align="center">
  <a href="https://multifarious.filkin.com/product/dvt-reminder/">Download</a> ·
  <a href="Docs/DVT%20Reminder%20-%20IT%20Deployment%20Guide.md">IT deployment</a> ·
  <a href="Docs/Design/TDD_DVT_Reminder.md">Design</a> ·
  <a href="CONTRIBUTING.md">Contributing</a>
</p>

## Why

Sitting still for hours slows the blood in your legs, and slow blood can clot.  That clot is Deep Vein Thrombosis.  The fix is simple: get up, move your legs and drink some water, several times a day.

Most people mean to, then forget while they work.  DVT Reminder sits in the tray and interrupts at the times you set.  Each reminder shows a short exercise with a picture.  Clive, the blood clot, looks worse the longer you go without proper exercise.

## The screens

<p align="center">
  <img src="Docs/images/reminder-male.png" width="330" alt="The Time to Move reminder for Seated Chest Openers, the picture showing a man doing the exercise, with its instructions, the time to the next reminder, Clive in the corner, and the I'm Moving and Settings buttons">
  <img src="Docs/images/reminder-female.png" width="330" alt="The same reminder with the picture showing a woman doing the exercise">
</p>

When it's time, the reminder opens on the monitor you chose, without taking the keyboard from what you're typing.  It shows the exercise, the time to the next reminder and Clive.  The pictures show the exercise done by a man or a woman, as you choose in **Settings**, **General**.  Press **I'm Moving!** to close it.  If you have done 15 minutes of vigorous exercise and had a drink of water, you can say so, and Clive goes back to healthy.

<p align="center">
  <img src="Docs/images/tray-menu.png" width="400" alt="The tray icon's menu: Show Reminder Now, Settings and Exit">
</p>

The app lives in the system tray.  Double-click the icon to show a reminder now, or right-click it for **Show Reminder Now**, **Settings**, **Check for Updates** and **Exit**.

<p align="center">
  <img src="Docs/images/settings-general.png" width="270" alt="The General settings tab: the monitor for reminders, the exercise pictures shown done by a woman, fixed interval every 30 minutes, scheduled times on, and Clive's warning level every 90 minutes">
  <img src="Docs/images/settings-scheduled.png" width="270" alt="The Scheduled Alarms tab: six alarms in time order, each with its time, its name, its days and its exercise">
  <img src="Docs/images/settings-exercises.png" width="270" alt="The Exercises tab, scrolled to the end of the list: the exercise routines, each with buttons to move it up or down, duplicate, edit or delete it">
</p>

| Settings tab | What it does |
|---|---|
| General | The monitor for reminders, who does the exercises in the pictures, the reminder interval, scheduled times on or off, how fast Clive gets worse, and the update check |
| Scheduled Alarms | Alarms at set times of day, each on chosen days and with its own exercise |
| Exercises | Add, edit, reorder, duplicate and delete exercises, or restore the defaults |

## What it does

- **Reminds you on time.**  At a fixed interval (30 minutes by default), at scheduled times of day, or both.  When an interval reminder and a scheduled alarm fall at the same time, both are shown, the scheduled one first.
- **Shows you what to do.**  It comes with 17 exercises, each with a picture, shown done by a man or a woman as you choose in Settings.  Add your own, with your own images (900 × 400 pixels recommended).  An exercise can be set as scheduled-only, which suits reminders that aren't exercise, such as medication.
- **Keeps count with Clive.**  Clive goes from healthy to warning to danger, one step every 90 minutes by default, until you confirm real exercise.
- **Stays out of the way.**  Reminders open on the monitor you choose, in the right place across monitors with different scaling, and never take keyboard focus.
- **Keeps itself up to date.**  It checks for a newer version once a day and offers it in the tray menu; it installs only when you choose.  Turn the check off in **Settings**, **General**.
- **Needs nothing else.**  It installs per user with no admin rights, and the installer includes .NET.  Settings are kept in `%AppData%\DVTReminder\settings.json`.

## Getting started

You need Windows 10 or 11, x64.

1. Download the installer from the [product page](https://multifarious.filkin.com/product/dvt-reminder/) and run `DVTReminderSetup-<version>.exe`.
2. Choose whether to add a desktop shortcut and start with Windows.  It installs to `%LocalAppData%\Programs\DVTReminder`.
3. Clive appears in the tray.  Right-click him for **Settings** and set your interval, alarms and exercises.

## For IT

The installer runs silently, with switches for the desktop shortcut and starting with Windows:

```powershell
DVTReminderSetup-<version>.exe /VERYSILENT /SUPPRESSMSGBOXES /DesktopIcon=1 /RunAtStartup=1
```

It installs for the user who runs it, so run it as that user.  The [IT deployment guide](Docs/DVT%20Reminder%20-%20IT%20Deployment%20Guide.md) gives every switch, the silent uninstall and the exit codes.

## Building from source

You need the .NET 8 SDK.  The installer also needs Inno Setup 6.

```powershell
git clone https://github.com/paulfilkin/DVT-Reminder.git
```

```powershell
cd DVT-Reminder
```

```powershell
dotnet run --project "DVT Reminder\DVTReminder.csproj"
```

To run the unit tests:

```powershell
dotnet test "tests\DVTReminder.Tests\DVTReminder.Tests.csproj"
```

To build the installer, publish self-contained, then compile the Inno Setup script.  The installer is written to `Releases\`:

```powershell
dotnet publish "DVT Reminder\DVTReminder.csproj" -c Release -r win-x64 --self-contained true
```

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "DVT Reminder\DVTReminder.iss"
```

That is for trying out only.  Releases are made with multifariousRelease, which sets the version and builds, signs and publishes the installer.

The project is `DVT Reminder\`, a WPF app on .NET 8.  Inside it, `Windows\` holds the reminder, settings and editor windows, `Models\` the settings, exercises and alarms, `Helpers\` monitor positioning and settings storage, and `Images\` the built-in exercise and Clive pictures.  `tests\DVTReminder.Tests\` holds the unit tests.  `.githooks\` holds the local `commit-msg` and `pre-push` hooks.

## Status

DVT Reminder is at version 1.4 and in daily use.  It runs on Windows only.  It's a reminder, not medical advice: if you're worried about DVT, talk to a doctor.  Bugs and ideas are welcome as [issues](https://github.com/paulfilkin/DVT-Reminder/issues/new/choose), and pull requests that follow [Contributing](CONTRIBUTING.md).

## Documentation

- [IT deployment guide](Docs/DVT%20Reminder%20-%20IT%20Deployment%20Guide.md): silent install and uninstall, switches and exit codes.
- [Changelog](Docs/CHANGELOG_DVT_Reminder.md): what changed in each version.
- [The design](Docs/Design/TDD_DVT_Reminder.md): the technical design, including the build and releases.
- [Working with Git](Docs/Working%20with%20Git.md): the commands for each step of a change.
- [Contributing](CONTRIBUTING.md): how changes get in.

## Licence

Copyright © 2026 multifarious.  Released under the [MIT Licence](LICENSE).
