# DVT Reminder - IT Deployment Guide

**Installer:** DVTReminderSetup-1.4.0.exe  
**Framework:** Self-contained .NET 8 (no runtime prerequisites)  
**Privileges:** Per-user install, run as the user who will use the app (no admin rights required)  
**Install location:** `%LocalAppData%\Programs\DVTReminder`

---

## Install as the User

Setup installs for the account that runs it, even when it runs elevated.  Everything goes into that account's profile and registry:

| What | Where |
|---|---|
| The program | `%LocalAppData%\Programs\DVTReminder` |
| Start menu shortcut | `%AppData%\Microsoft\Windows\Start Menu\Programs\DVT Reminder` |
| Startup shortcut (`/RunAtStartup=1`) | `%AppData%\Microsoft\Windows\Start Menu\Programs\Startup` |
| Desktop shortcut (`/DesktopIcon=1`) | The account's desktop |
| Uninstall entry | `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53}_is1` |

Run by another administrator, or by a deployment tool as SYSTEM, setup installs into that account's profile instead.  The user doesn't get the app: it doesn't start for them, it isn't in their Start menu, and they can't remove it from Settings > Apps.  As SYSTEM, the program goes into `C:\Windows\System32\config\systemprofile\AppData\Local\Programs\DVTReminder`.

Run setup in the user's own context:

- **Intune:** a Win32 app with Install behavior set to User.
- **Configuration Manager:** a deployment type with Installation behavior set to Install for user.
- **Group Policy:** a user logon script, not a computer startup script.

To check where it went, look for the uninstall entry under the user's own key, or for the program folder in their profile:

```
reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53}_is1" /v InstallLocation
```

## Silent Install

```
DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES [options]
```

| Parameter | Values | Description |
|---|---|---|
| `/VERYSILENT` | - | No UI at all |
| `/SILENT` | - | Shows progress bar only |
| `/SUPPRESSMSGBOXES` | - | Suppresses error dialogs |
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

## Removing a Copy Installed Under Another Account

**Finding it.**  In PowerShell as an administrator, list the program folders in every profile and the SYSTEM profile:

```powershell
Get-Item C:\Users\*\AppData\Local\Programs\DVTReminder, C:\Windows\System32\config\systemprofile\AppData\Local\Programs\DVTReminder -ErrorAction SilentlyContinue
```

and the uninstall entries in every registry hive that is loaded.  The SYSTEM account's is `S-1-5-18`, and another user's hive is loaded only while they are signed in:

```powershell
Get-ChildItem Registry::HKEY_USERS -ErrorAction SilentlyContinue | ForEach-Object { Get-ItemProperty "Registry::$($_.Name)\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53}_is1" -ErrorAction SilentlyContinue } | Select-Object PSPath, DisplayVersion, InstallLocation
```

**Uninstalling it.**  Run that copy's uninstaller as the account that installed it, so it removes the shortcuts and the uninstall entry from that account's profile.  For a copy installed as SYSTEM, run it as SYSTEM through the same deployment tool:

```
"C:\Windows\System32\config\systemprofile\AppData\Local\Programs\DVTReminder\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES
```

**Removing it by hand**, where the uninstaller can't run as that account.  As an administrator, delete from that account's profile:

- the program folder, `AppData\Local\Programs\DVTReminder`;
- `AppData\Roaming\Microsoft\Windows\Start Menu\Programs\DVT Reminder`, and `DVT Reminder.lnk` in `...\Programs\Startup` and on its desktop;
- the uninstall key above, under `HKEY_USERS\<the account's SID>`.  For a user who isn't signed in, load their hive first with `reg load HKU\DVTUser C:\Users\<name>\NTUSER.DAT`, delete the key under `HKU\DVTUser`, then `reg unload HKU\DVTUser`;
- the settings and log, `AppData\Roaming\DVTReminder` and `AppData\Local\DVTReminder`, if they aren't wanted.

Then install it again as the user.

## Running Copies

Setup and uninstall close DVT Reminder first if it is running for the user, including a copy of 1.4.0.  When setup closed a running copy, it starts the new version when it finishes, also in a silent install.  If a copy can't be closed, setup stops with exit code 1 and nothing is changed.

## Updates

From 1.4.1, DVT Reminder checks for a newer version a minute after it starts and then every 24 hours.  It asks `https://multifarious.filkin.com/wp-json/multifarious-updates/v1/products/dvt-reminder/latest`, sending only its own version, and uses the Windows proxy settings.  The download comes from the same host.  If the check can't reach the server, nothing is shown to the user.

A newer version is offered in the tray menu and in one tray notification.  Nothing is installed until the user chooses Install.  The installer is checked against the release's signature and checksum, then runs silently: it closes DVT Reminder, installs for the same user, keeps the settings and starts the new version.

To turn the automatic check off, untick **Check for updates automatically** in Settings, General, or set `"CheckAutomatically": false` in the `"Updates"` section of the user's `settings.json` while DVT Reminder isn't running.  The user can still check from the tray menu.

## Exit Codes

| Code | Meaning |
|---|---|
| 0 | Success |
| 1 | Setup failed to initialise, or DVT Reminder couldn't be closed |
| 2 | User cancelled (interactive only) |
| 3 | Fatal error during install |
| 4 | Install not possible (e.g. architecture mismatch) |

## Notes

- Per-user install - no elevation prompt, no admin rights needed; run it as the user (see Install as the User)
- Self-contained - no .NET runtime or other dependencies required
- Settings stored in `%AppData%\DVTReminder\settings.json`
- Error log in `%LocalAppData%\DVTReminder\logs`, one file a day, kept for 14 days and at most 1 MB a day.  User names in paths are replaced, so it can be sent for support.  Uninstalling doesn't remove it
- Use `start /wait` in scripts to wait for completion and check exit code
