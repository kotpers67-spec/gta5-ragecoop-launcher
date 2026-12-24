#define MyAppName "GTA 5 RageCoop Launcher"
#define MyAppVersion "2.1.1"
#define MyAppPublisher "kotpers67-spec"
#define MyAppURL "https://github.com/kotpers67-spec/gta5-ragecoop-launcher"
#define MyAppExeName "GTA5RageCoopLauncher.exe"

[Setup]
AppId={{C78DF2A1-94B2-4E38-A39B-89E9F034C0A8}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\GTA 5 RageCoop Launcher
DefaultGroupName=GTA 5 RageCoop Launcher
DisableProgramGroupPage=no
OutputDir=..\release_output
OutputBaseFilename=GTA5RageCoopLauncher-v2.1.1-Setup
SetupIconFile=..\GTA5RageCoopLauncher\Assets\AppIcon.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Copy all published standalone files
Source: "..\dist\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\AppIcon.ico"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\AppIcon.ico"; Tasks: desktopicon

[Registry]
; Register custom protocol ragecoop:// for current user
Root: HKCU; Subkey: "Software\Classes\ragecoop"; ValueType: string; ValueName: ""; ValueData: "URL:RageCoop Protocol"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\ragecoop"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\ragecoop\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"",0"
Root: HKCU; Subkey: "Software\Classes\ragecoop\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
