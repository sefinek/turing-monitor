#ifndef AppVersion
  #error Pass AppVersion, Architecture, SourceDir, RepoRoot, OutputDir and OutputName with /D.
#endif

#define AppGuid "C39F3E35-7E1E-4A1E-958E-1A9D2ED032A7"
#define AppMutexName "TuringMonitor-" + AppGuid
#define AppName "Turing Monitor"
#define AppExeName "Turing Monitor.exe"
#define AutostartName "TuringMonitor"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

#include "dependencies\CodeDependencies.iss"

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
DisableDirPage=no
DirExistsWarning=no
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
LicenseFile={#RepoRoot}\LICENSE
ArchitecturesAllowed={#Architecture}
ArchitecturesInstallIn64BitMode={#Architecture}
SetupArchitecture=x64
#if Architecture == "arm64"
MinVersion=10.0.22000
#else
MinVersion=10.0.19041
#endif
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

#call EmitLanguagesSection

[CustomMessages]
english.CreateStartMenuIcon=Create a &Start Menu shortcut
arabic.CreateStartMenuIcon=إنشاء اختصار في قائمة &ابدأ
armenian.CreateStartMenuIcon=Ստեղծել &Մեկնարկ ընտրացանկի դյուրանցում
brazilianportuguese.CreateStartMenuIcon=Criar um atalho no menu &Iniciar
bulgarian.CreateStartMenuIcon=Създаване на пряк път в менюто &Старт
catalan.CreateStartMenuIcon=Crea una drecera al menú &Inici
chinesesimplified.CreateStartMenuIcon=创建开始菜单快捷方式(&S)
chinesetraditional.CreateStartMenuIcon=建立開始功能表捷徑(&S)
corsican.CreateStartMenuIcon=Creà un culligamentu in u &menu Start
czech.CreateStartMenuIcon=Vytvořit zástupce v nabídce &Start
danish.CreateStartMenuIcon=Opret en genvej i &Startmenuen
dutch.CreateStartMenuIcon=Snelkoppeling aanmaken in het &Startmenu
finnish.CreateStartMenuIcon=Luo pikakuvake &Käynnistä-valikkoon
french.CreateStartMenuIcon=Créer un raccourci dans le menu &Démarrer
german.CreateStartMenuIcon=Verknüpfung im &Startmenü erstellen
hebrew.CreateStartMenuIcon=צור קיצור דרך ב&תפריט התחלה
hungarian.CreateStartMenuIcon=Parancsikon létrehozása a &Start menüben
icelandic.CreateStartMenuIcon=Búa til flýtileið í &upphafsvalmynd
italian.CreateStartMenuIcon=Crea un collegamento nel menu &Start
japanese.CreateStartMenuIcon=スタートメニューにショートカットを作成する(&S)
korean.CreateStartMenuIcon=시작 메뉴에 바로 가기 만들기(&S)
lithuanian.CreateStartMenuIcon=Sukurti nuorodą meniu &Pradėti
norwegian.CreateStartMenuIcon=Opprett snarvei i &Start-menyen
polish.CreateStartMenuIcon=Utwórz skrót w &menu Start
portuguese.CreateStartMenuIcon=Criar um atalho no menu &Iniciar
russian.CreateStartMenuIcon=Создать ярлык в меню &Пуск
slovak.CreateStartMenuIcon=Vytvoriť skratku v ponuke &Štart
slovenian.CreateStartMenuIcon=Ustvari bližnjico v meniju &Start
spanish.CreateStartMenuIcon=Crear un acceso directo en el menú &Inicio
swedish.CreateStartMenuIcon=Skapa en genväg i &Start-menyn
tamil.CreateStartMenuIcon=தொடக்க மெனுவில் குறுக்குவழி உருவாக்கு(&S)
thai.CreateStartMenuIcon=สร้างทางลัดใน&เมนูเริ่ม
turkish.CreateStartMenuIcon=&Başlat menüsüne kısayol oluştur
ukrainian.CreateStartMenuIcon=Створити ярлик у меню &Пуск
AppRunningOnUninstall={#AppName} is currently running.%n%nWould you like to close it?
AppCloseFailed={#AppName} couldn't be closed. Please close it manually and try again.
polish.AppRunningOnUninstall={#AppName} jest obecnie uruchomiony.%n%nCzy chcesz go zamknąć?
polish.AppCloseFailed=Nie udało się zamknąć {#AppName}. Zamknij go ręcznie i spróbuj ponownie.

[Tasks]
Name: "CreateDesktopIcon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Check: not IsUpdating
Name: "CreateStartMenuIcon"; Description: "{cm:CreateStartMenuIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Check: not IsUpdating

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "\README.md"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#RepoRoot}\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Desktop
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Check: KeepDesktopShortcut
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: CreateDesktopIcon; Check: not IsUpdating

; Start Menu
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Check: KeepStartMenuShortcut
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: CreateStartMenuIcon; Check: not IsUpdating

[Run]
Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: not IsUpdating
Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Flags: nowait postinstall runasoriginaluser; Check: IsUpdating

[Code]
var
  // Taken before the previous version's uninstaller runs - it deletes the shortcuts unconditionally.
  HadDesktopShortcut, HadStartMenuShortcut: Boolean;

function HasParam(const Name: String): Boolean;
var
  i: Integer;
begin
  Result := False;
  for i := 1 to ParamCount do
    if CompareText(ParamStr(i), Name) = 0 then
    begin
      Result := True;
      Exit;
    end;
end;

function IsUpdating(): Boolean;
begin
  Result := HasParam('/UPDATE');
end;

// Passed to the previous version's uninstaller by an upgrade (UninstallPreviousVersion): autostart has to survive that.
function KeepsAutostart(): Boolean;
begin
  Result := HasParam('/KEEPAUTOSTART');
end;

function KeepDesktopShortcut(): Boolean;
begin
  Result := IsUpdating() and HadDesktopShortcut;
end;

function KeepStartMenuShortcut(): Boolean;
begin
  Result := IsUpdating() and HadStartMenuShortcut;
end;

function GetUninstallString(): String;
var
  Key: String;
begin
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#AppGuid}}_is1';
  Result := '';
  if not RegQueryStringValue(HKCU, Key, 'UninstallString', Result) then
    RegQueryStringValue(HKLM, Key, 'UninstallString', Result);
end;

function InitializeSetup(): Boolean;
var
  Waited: Integer;
begin
  // Whoever starts an update exits right away - give the app a moment to close before AppMutex is checked.
  Waited := 0;
  while IsUpdating() and CheckForMutexes('{#AppMutexName}') and (Waited < 15000) do
  begin
    Sleep(250);
    Waited := Waited + 250;
  end;

  HadDesktopShortcut := FileExists(ExpandConstant('{autodesktop}\{#AppName}.lnk'));
  HadStartMenuShortcut := FileExists(ExpandConstant('{autoprograms}\{#AppName}.lnk'));

#if Architecture == "x64compatible"
  // The x64 build needs the x64 runtime even when it runs on ARM64.
  Dependency_ForceX64 := True;
#endif
  Dependency_AddDotNet110Desktop;
  Result := True;
end;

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

// Removes the previous version first, so files it had and this one doesn't (renamed or dropped DLLs) don't stay behind.
procedure UninstallPreviousVersion();
var
  UninstallString: String;
  ResultCode: Integer;
begin
  UninstallString := RemoveQuotes(GetUninstallString());
  if UninstallString = '' then Exit;

  if not Exec(UninstallString, '/VERYSILENT /NORESTART /SUPPRESSMSGBOXES /KEEPAUTOSTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log(Format('UninstallPreviousVersion: failed to start "%s"', [UninstallString]))
  else if ResultCode <> 0 then
    Log(Format('UninstallPreviousVersion: "%s" exited with code %d', [UninstallString, ResultCode]));
end;

procedure RemoveAutostart();
var
  Command: String;
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\schtasks.exe'), '/Delete /TN {#AutostartName} /F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  // The Run entry goes only when it starts this installation, not a portable copy elsewhere.
  if RegQueryStringValue(HKCU, '{#RunKey}', '{#AutostartName}', Command) and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, '{#RunKey}', '{#AutostartName}');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usUninstall) and not KeepsAutostart() then
    RemoveAutostart();
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then UninstallPreviousVersion();
end;
