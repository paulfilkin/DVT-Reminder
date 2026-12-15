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

[Run]
; Option to launch after install
Filename: "{app}\DVTReminder.exe"; Description: "Launch DVT Reminder"; Flags: nowait postinstall skipifsilent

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
