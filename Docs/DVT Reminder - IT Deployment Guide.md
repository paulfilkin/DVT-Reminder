# DVT Reminder - IT Deployment Guide

**Installer:** DVTReminderSetup-1.4.0.exe  
**Framework:** Self-contained .NET 8 (no runtime prerequisites)  
**Privileges:** Per-user install (no admin rights required)  
**Install location:** `%LocalAppData%\Programs\DVTReminder`

---

## Silent Install

```
DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES [options]
```

| Parameter | Values | Description |
|---|---|---|
| `/VERYSILENT` | — | No UI at all |
| `/SILENT` | — | Shows progress bar only |
| `/SUPPRESSMSGBOXES` | — | Suppresses error dialogs |
| `/DesktopIcon=1` | `0` or `1` (default `0`) | Create desktop shortcut |
| `/RunAtStartup=1` | `0` or `1` (default `0`) | Add to user's Windows startup |
| `/DIR="path"` | Custom path | Override install directory |
| `/TASKS="list"` | `desktopicon`, `startupicon` | Alternative to custom params |

## Examples

Full deployment with desktop icon and startup:
```
DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /DesktopIcon=1 /RunAtStartup=1
```

Startup only, no desktop icon:
```
DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /RunAtStartup=1
```

Using Inno's native task syntax:
```
DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /TASKS="desktopicon,startupicon"
```

## Silent Uninstall

```
"%LocalAppData%\Programs\DVTReminder\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES
```

A silent uninstall keeps the user's settings in `%AppData%\DVTReminder`.  To remove them too, delete that folder after the uninstall.  An interactive uninstall asks.

## Running Copies

Setup and uninstall close DVT Reminder first if it is running for the user, including a copy of 1.4.0.  When setup closed a running copy, it starts the new version when it finishes, also in a silent install.  If a copy can't be closed, setup stops with exit code 1 and nothing is changed.

## Exit Codes

| Code | Meaning |
|---|---|
| 0 | Success |
| 1 | Setup failed to initialise, or DVT Reminder couldn't be closed |
| 2 | User cancelled (interactive only) |
| 3 | Fatal error during install |
| 4 | Install not possible (e.g. architecture mismatch) |

## Notes

- Per-user install — no elevation prompt, no admin rights needed
- Self-contained — no .NET runtime or other dependencies required
- Settings stored in `%AppData%\DVTReminder\settings.json`
- Error log in `%LocalAppData%\DVTReminder\logs`, one file a day, kept for 14 days and at most 1 MB a day.  User names in paths are replaced, so it can be sent for support.  Uninstalling doesn't remove it
- Use `start /wait` in scripts to wait for completion and check exit code
