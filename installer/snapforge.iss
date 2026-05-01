; Inno Setup script for SnapForge.
; Compiled on the Windows CI runner (Inno Setup 6 is preinstalled on
; windows-latest images). Driven by the release workflow:
;   ISCC.exe /DAppVersion=0.1.0 /DSourceDir=publish\win-x64 installer\snapforge.iss

#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

#ifndef SourceDir
  #define SourceDir "..\publish\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\artifacts"
#endif

#define AppName "SnapForge"
#define AppPublisher "SnapForge contributors"
#define AppURL "https://github.com/miksik454/snapforge"
#define AppExeName "SnapForge.exe"

[Setup]
; Unique application id — changing this would create a "different app" for
; existing installations, breaking upgrade-in-place.
AppId={{BCB1E1F4-3C3D-4D6E-8B65-1E89D1B8C5EE}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
AppUpdatesURL={#AppURL}/releases
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=SnapForge-Setup-{#AppVersion}
Compression=lzma2/ultra
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExeName}
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany={#AppPublisher}
VersionInfoProductName={#AppName}
VersionInfoProductVersion={#AppVersion}
MinVersion=10.0.17763
CloseApplications=force

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Launch SnapForge when I sign in"; GroupDescription: "Startup options:"; Flags: unchecked

[Files]
; Single-file publish drops one big SnapForge.exe plus a handful of native
; runtime assets (WebView, etc.). We ship everything from publish/win-x64
; and let Inno Setup recurse.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
; Auto-start is opt-in; the installer writes the same Run-key SnapForge would
; flip via Settings. Uninstall removes it.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExeName}"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
