; DVT Reminder installer (Inno Setup 6).
;
; Build first, from the repository root:
;   dotnet publish "DVT Reminder\DVTReminder.csproj" -c Release -r win-x64 --self-contained true
; then:
;   & "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "DVT Reminder\DVTReminder.iss"
;
; The setup executable is written to Releases\ (untracked).  The version appears on four lines below and must
; match <Version> in DVTReminder.csproj.  Releases are made with multifariousRelease, which sets all five lines;
; never change them by hand.  Never change AppId: Inno Setup uses it to upgrade an existing installation in place.

[Setup]
; Basic Information
AppName=DVT Reminder
AppVersion=1.4.0
AppVerName=DVT Reminder 1.4.0
VersionInfoVersion=1.4.0.0
AppPublisher=multifarious
AppPublisherURL=https://multifarious.filkin.com/
AppId={{7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53}
DefaultDirName={autopf}\DVTReminder
DefaultGroupName=DVT Reminder
UninstallDisplayIcon={app}\DVTReminder.exe
Compression=lzma2
SolidCompression=yes
OutputDir=..\Releases
OutputBaseFilename=DVTReminderSetup-1.4.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
SetupIconFile=icon.ico
PrivilegesRequired=lowest
; The app's single-instance mutex (App.InstanceName in App.xaml.cs).  InitializeSetup and InitializeUninstall close
; the running copy first; this stops setup or uninstall going ahead if one is still running.
AppMutex=DVTReminder-7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53

[Files]
; Include everything from the publish folder (self-contained)
Source: "bin\Release\net8.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
; Explicitly include the icon file
Source: "icon.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Start Menu shortcut
Name: "{group}\DVT Reminder"; Filename: "{app}\DVTReminder.exe"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"
; Desktop shortcut
Name: "{autodesktop}\DVT Reminder"; Filename: "{app}\DVTReminder.exe"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"; Tasks: desktopicon
; Windows Startup shortcut
Name: "{userstartup}\DVT Reminder"; Filename: "{app}\DVTReminder.exe"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"; Tasks: startupicon

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop icon"; GroupDescription: "Additional icons:"
Name: "startupicon"; Description: "Run DVT Reminder at &Windows startup"; GroupDescription: "Additional options:"

[UninstallDelete]
; The uninstaller removes every file but has left the empty install folder behind (issue 15); remove it only if empty
Type: dirifempty; Name: "{app}"

[Run]
; Option to launch after install, when the app wasn't already running
Filename: "{app}\DVTReminder.exe"; Description: "Launch DVT Reminder"; Flags: nowait postinstall skipifsilent; Check: not AppWasRunning
; Setup closed a running copy, so start the new one, also in a silent install
Filename: "{app}\DVTReminder.exe"; Flags: nowait; Check: AppWasRunning

[Code]
// Support custom command-line parameters for silent/automated deployment:
//   /DesktopIcon=1    - Create desktop shortcut
//   /RunAtStartup=1   - Add to Windows startup
//
// Usage examples:
//   DVTReminderSetup-1.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /DesktopIcon=1 /RunAtStartup=1
//   DVTReminderSetup-1.4.0.exe /SILENT /DesktopIcon=1
//
// Inno's native /TASKS parameter also works:
//   DVTReminderSetup-1.4.0.exe /VERYSILENT /TASKS="desktopicon,startupicon"

function HasCustomParams: Boolean;
begin
  Result := (ExpandConstant('{param:DesktopIcon|0}') <> '0') or
            (ExpandConstant('{param:RunAtStartup|0}') <> '0');
end;

function ParamEnabled(ParamName: String): Boolean;
begin
  Result := ExpandConstant('{param:' + ParamName + '|0}') = '1';
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Tasks: String;
begin
  // When on the tasks page during silent install with custom params,
  // set task checkboxes according to the command-line parameters
  if (CurPageID = wpSelectTasks) and WizardSilent and HasCustomParams then
  begin
    Tasks := '';
    if ParamEnabled('DesktopIcon') then
      Tasks := 'desktopicon';
    if ParamEnabled('RunAtStartup') then
    begin
      if Tasks <> '' then
        Tasks := Tasks + ',';
      Tasks := Tasks + 'startupicon';
    end;
    WizardSelectTasks(Tasks);
  end;
end;

// Closing the running app (issue 15).  The app holds the mutex in AppMutex and waits on an exit event; setting
// the event makes it remove its tray icon and end.  1.4.0 has neither, so taskkill ends any copy that is left.
// Inno Setup calls InitializeSetup before it checks AppMutex, so the app is closed there; if setup then stops
// without installing, DeinitializeSetup starts the old copy again.

const
  InstanceName = 'DVTReminder-7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53';
  EVENT_MODIFY_STATE = $0002;
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53}_is1';

var
  WasRunning: Boolean;
  InstallDone: Boolean;
  PreviousExe: String;

function OpenEvent(dwDesiredAccess: DWORD; bInheritHandle: BOOL; lpName: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(hEvent: THandle): BOOL;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(hObject: THandle): BOOL;
  external 'CloseHandle@kernel32.dll stdcall';

// Closes every running copy for this user; true when one was running.
function CloseRunningApp: Boolean;
var
  Handle: THandle;
  I, ResultCode: Integer;
begin
  Result := False;

  Handle := OpenEvent(EVENT_MODIFY_STATE, False, InstanceName + '-Exit');
  if Handle <> 0 then
  begin
    Result := True;
    SetEvent(Handle);
    CloseHandle(Handle);
    // Up to 5 seconds for it to end cleanly
    for I := 1 to 50 do
    begin
      if not CheckForMutexes(InstanceName) then
        Break;
      Sleep(100);
    end;
    Log('Asked the running DVT Reminder to exit');
  end;

  // A copy of 1.4.0, or one that didn't end
  if Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM DVTReminder.exe', '', SW_HIDE,
          ewWaitUntilTerminated, ResultCode) and (ResultCode = 0) then
  begin
    Result := True;
    Log('Ended DVT Reminder with taskkill');
    Sleep(500);
  end;
end;

function AppWasRunning: Boolean;
begin
  Result := WasRunning;
end;

function InitializeSetup: Boolean;
var
  Dir: String;
begin
  if RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', Dir) then
    PreviousExe := AddBackslash(Dir) + 'DVTReminder.exe';
  WasRunning := CloseRunningApp;
  Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    InstallDone := True;
end;

procedure DeinitializeSetup;
var
  ResultCode: Integer;
begin
  // Setup closed the app but didn't install: start the old copy again
  if WasRunning and not InstallDone and (PreviousExe <> '') and FileExists(PreviousExe) then
    ExecAsOriginalUser(PreviousExe, '', ExtractFileDir(PreviousExe), SW_SHOWNORMAL, ewNoWait, ResultCode);
end;

function InitializeUninstall: Boolean;
begin
  CloseRunningApp;
  Result := True;
end;

// An interactive uninstall offers to remove the settings; a silent one keeps them.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsDir: String;
begin
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
  begin
    SettingsDir := ExpandConstant('{userappdata}\DVTReminder');
    if DirExists(SettingsDir) and
       (MsgBox('Do you also want to remove your DVT Reminder settings, including your own exercises and alarms?' + #13#10#13#10 +
               'Pictures you chose for your own exercises are not removed.',
               mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES) then
      DelTree(SettingsDir, True, True, True);
  end;
end;
