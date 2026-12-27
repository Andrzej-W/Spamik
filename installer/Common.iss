; Common part of the installers of both applications for Inno Setup 7. The including file defines:
;   AppName - name of the application, its project, program file and mutex,
;   AppGuid - identifier of the application in Windows. It must never change, because updates are recognized by it.

#define ExeName AppName + ".exe"
#define PublishDir "..\artifacts\publish\" + AppName
#define FileVersion GetVersionNumbersString(PublishDir + "\" + ExeName)
#define AppVersion Copy(FileVersion, 1, RPos(".", FileVersion) - 1)

; The runtime is not a part of the installer. It is downloaded from Microsoft only when it is missing.
; After changing the version, change also the size and the SHA-256 checksum of the file.
#define RuntimeMajor "11"
#define RuntimeVersion "11.0.1"
#define RuntimeSize "62426352"
#define RuntimeHash "65e4fc8730d6746eaab5a30bf7d10696c54c1cd89578a4394d0beac791a0d367"
#define RuntimeUrl "https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/" + RuntimeVersion + "/windowsdesktop-runtime-" + RuntimeVersion + "-win-x64.exe"

[Setup]
AppId={{{#AppGuid}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#FileVersion}
SetupIconFile=..\src\{#AppName}\Assets\{#AppName}.ico
UninstallDisplayIcon={app}\{#ExeName}
OutputDir=..\artifacts
OutputBaseFilename={#AppName}-{#AppVersion}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern dynamic
; Windows 10 version 1607 and Windows Server 2016.
MinVersion=10.0.14393
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
; The user chooses between an installation for all users, which needs administrator rights, and only for the current one.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
DisableReadyPage=no
ShowLanguageDialog=no
; The user's own Startup folder is used only to remove the shortcut that the application may have created there.
UsedUserAreasWarning=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"

[CustomMessages]
en.AutostartGroup=Starting the application:
pl.AutostartGroup=Uruchamianie programu:
en.Autostart=Start the application automatically after the user signs in?
pl.Autostart=Czy automatycznie uruchamiać program po zalogowaniu użytkownika?
en.InstallingRuntime=Installing .NET Desktop Runtime {#RuntimeVersion}...
pl.InstallingRuntime=Instalowanie środowiska .NET Desktop Runtime {#RuntimeVersion}...
en.RuntimeFailed=.NET Desktop Runtime {#RuntimeMajor} has not been installed (code %1). {#AppName} needs it to start. Install it from this page:%n%nhttps://dotnet.microsoft.com/download/dotnet/{#RuntimeMajor}.0
pl.RuntimeFailed=Środowisko .NET Desktop Runtime {#RuntimeMajor} nie zostało zainstalowane (kod %1). {#AppName} potrzebuje go do działania. Zainstaluj je z tej strony:%n%nhttps://dotnet.microsoft.com/download/dotnet/{#RuntimeMajor}.0
en.CloseApplication={#AppName} is still running. Close it using the menu of its icon in the notification area and try again.
pl.CloseApplication={#AppName} nadal działa. Zamknij go w menu jego ikony w obszarze powiadomień i spróbuj ponownie.
en.DeleteData=Do you also want to delete the settings, rules, statistics and saved passwords of {#AppName}?%n%nThey are in the folder:%n%1%n%nChoose No if you plan to install {#AppName} again.
pl.DeleteData=Czy usunąć także ustawienia, reguły, statystyki i zapisane hasła programu {#AppName}?%n%nZnajdują się w folderze:%n%1%n%nWybierz Nie, jeśli planujesz ponownie zainstalować program {#AppName}.

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"; GroupDescription: "{cm:AutostartGroup}"

[InstallDelete]
; Names and sets of these files change with the version of the library, so an update would leave the old ones.
Type: files; Name: "{app}\DevExpress.*.dll"
Type: filesandordirs; Name: "{app}\wwwroot"
Type: files; Name: "{autostartup}\{#AppName}.lnk"; Tasks: not autostart

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "{#RuntimeUrl}"; DestDir: "{tmp}"; DestName: "dotnet-runtime.exe"; ExternalSize: {#RuntimeSize}; Hash: "{#RuntimeHash}"; Flags: external download ignoreversion deleteafterinstall; Check: IsRuntimeMissing; AfterInstall: InstallRuntime

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#ExeName}"; Parameters: "--show"
Name: "{autostartup}\{#AppName}"; Filename: "{app}\{#ExeName}"; Parameters: "--autostart"; Tasks: autostart

[Run]
Filename: "{app}\{#ExeName}"; Parameters: "--show"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: not IsRuntimeMissing

[UninstallDelete]
; The application creates this shortcut when the user turns on automatic starting in its settings.
Type: files; Name: "{userstartup}\{#AppName}.lnk"
; Working files of the browser that displays the window of SpamikB. They contain no data of the user.
Type: filesandordirs; Name: "{localappdata}\{#AppName}\WebView2"

[Code]
const
  // Held by the running application, separately in every Windows session.
  RunningMutex = '{#AppName}';
  RestartNeeded = 3010;

var
  AreTasksUpdated: Boolean;
  IsRestartNeeded: Boolean;

function IsRuntimeMissing: Boolean;
var
  Folder: String;
  Found: TFindRec;
begin
  if not RegQueryStringValue(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Folder) then
    Folder := ExpandConstant('{commonpf64}\dotnet');

  // Preview versions have a hyphen in the name and cannot run the application.
  Result := True;
  if FindFirst(AddBackslash(Folder) + 'shared\Microsoft.WindowsDesktop.App\{#RuntimeMajor}.*', Found) then
  try
    repeat
      if (Found.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0) and (Pos('-', Found.Name) = 0) then
        Result := False;
    until not Result or not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

procedure InstallRuntime;
var
  Code: Integer;
begin
  WizardForm.StatusLabel.Caption := CustomMessage('InstallingRuntime');
  WizardForm.FilenameLabel.Caption := '';

  // The runtime is always installed for all users, so Windows asks for administrator rights here.
  if not ShellExec('runas', ExpandConstant('{tmp}\dotnet-runtime.exe'), '/install /passive /norestart', '',
    SW_SHOW, ewWaitUntilTerminated, Code) then
    Log('The runtime installer has not been started: ' + SysErrorMessage(Code));

  IsRestartNeeded := Code = RestartNeeded;
  if IsRuntimeMissing then
    SuppressibleMsgBox(FmtMessage(CustomMessage('RuntimeFailed'), [IntToStr(Code)]), mbError, MB_OK, IDOK);
end;

function NeedRestart: Boolean;
begin
  Result := IsRestartNeeded;
end;

// During an update keeps the current choice, which the user may have changed in the application.
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and not AreTasksUpdated then
  begin
    AreTasksUpdated := True;
    if (WizardForm.PrevAppDir <> '') and (ExpandConstant('{param:TASKS|}{param:MERGETASKS|}') = '') then
      if FileExists(ExpandConstant('{autostartup}\{#AppName}.lnk')) then
        WizardSelectTasks('autostart')
      else
        WizardSelectTasks('!autostart');
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  // The application belongs to the user who started the installer, even if it works as an administrator now.
  if CheckForMutexes(RunningMutex) and FileExists(ExpandConstant('{app}\{#ExeName}')) then
    ExecAsOriginalUser(ExpandConstant('{app}\{#ExeName}'), '--exit', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Code);

  if CheckForMutexes(RunningMutex) then
    Result := CustomMessage('CloseApplication');
end;

function InitializeUninstall: Boolean;
var
  Code: Integer;
begin
  if CheckForMutexes(RunningMutex) then
    Exec(ExpandConstant('{app}\{#ExeName}'), '--exit', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Code);

  Result := True;
  while Result and CheckForMutexes(RunningMutex) do
    Result := SuppressibleMsgBox(CustomMessage('CloseApplication'), mbError, MB_RETRYCANCEL, IDCANCEL) = IDRETRY;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Folder: String;
begin
  Folder := ExpandConstant('{localappdata}\{#AppName}');
  if (CurUninstallStep = usPostUninstall) and DirExists(Folder) then
    if SuppressibleMsgBox(FmtMessage(CustomMessage('DeleteData'), [Folder]), mbConfirmation,
      MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
      DelTree(Folder, True, True, True);
end;
