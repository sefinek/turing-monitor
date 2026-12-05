#ifndef AppVersion
  #error Pass AppVersion, Architecture, SourceDir, RepoRoot, OutputDir and OutputName with /D.
#endif

#define AppGuid "C39F3E35-7E1E-4A1E-958E-1A9D2ED032A7"
#define AppMutexName "TuringMonitor-" + AppGuid
#define AppName "Turing Monitor"
#define AppExeName "Turing Monitor.exe"
#define AutostartName "TuringMonitor"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{{#AppGuid}}
AppMutex={#AppMutexName}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup
AppPublisher=Sefinek
AppPublisherURL=https://sefinek.net
AppSupportURL=https://github.com/sefinek/turing-monitor/issues
AppUpdatesURL=https://github.com/sefinek/turing-monitor/releases
AppCopyright=Copyright (C) 2026 Sefinek
AppContact=contact@sefinek.net
DefaultDirName={autopf}\{#AppName}
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
LicenseFile={#RepoRoot}\LICENSE
ArchitecturesAllowed={#Architecture}
ArchitecturesInstallIn64BitMode={#Architecture}
SetupArchitecture=x64
; Program Files on purpose: the app can register itself to start elevated, so its files must not be writable without administrator rights.
PrivilegesRequired=admin
DisableProgramGroupPage=yes
AlwaysShowDirOnReadyPage=yes
ShowLanguageDialog=auto
CloseApplications=yes
Compression=lzma2/max
SolidCompression=yes
WizardStyle=classic dark

SetupIconFile={#RepoRoot}\app.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[CustomMessages]
english.CreateStartMenuIcon=Create a &Start Menu shortcut
english.AppRunningOnUninstall={#AppName} is currently running.%n%nWould you like to close it?
english.AppCloseFailed={#AppName} couldn't be closed. Please close it manually and try again.
polish.CreateStartMenuIcon=Utwórz skrót w &menu Start
polish.AppRunningOnUninstall={#AppName} jest obecnie uruchomiony.%n%nCzy chcesz go zamknąć?
polish.AppCloseFailed=Nie udało się zamknąć {#AppName}. Zamknij go ręcznie i spróbuj ponownie.

[Tasks]
Name: "CreateDesktopIcon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "CreateStartMenuIcon"; Description: "{cm:CreateStartMenuIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: CreateDesktopIcon
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: CreateStartMenuIcon

[Run]
Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN {#AutostartName} /F"; Flags: runhidden; RunOnceId: "RemoveAutostartTask"

[Code]
function InitializeUninstall(): Boolean;
var
  ResultCode: Integer;
begin
  Result := True;
  if not CheckForMutexes('{#AppMutexName}') then Exit;

  if SuppressibleMsgBox(CustomMessage('AppRunningOnUninstall'), mbConfirmation, MB_YESNO, IDYES) <> IDYES then
  begin
    Result := False;
    Exit;
  end;

  if not Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im "{#AppExeName}"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
  begin
    SuppressibleMsgBox(CustomMessage('AppCloseFailed'), mbError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;
  Sleep(1500);
end;

// Removes the autostart entry only when it starts this installation, not a portable copy elsewhere.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep <> usUninstall then Exit;

  if RegQueryStringValue(HKCU, '{#RunKey}', '{#AutostartName}', Command) and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, '{#RunKey}', '{#AutostartName}');
end;
