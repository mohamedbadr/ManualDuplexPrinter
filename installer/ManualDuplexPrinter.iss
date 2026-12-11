; Inno Setup 6 script. Build it with build.ps1, which publishes the app first and passes AppVersion.
#ifndef AppVersion
  #error Run installer\build.ps1 instead of compiling this script directly.
#endif

#define AppName "Manual Duplex Printer"
#define AppExe "ManualDuplexPrinter.exe"
#define Publish "..\artifacts\publish"

[Setup]
; Identifies the app for upgrades and uninstall. Never change it.
AppId={{7B0E5C2A-4D19-4F7B-9C86-2A1D53E0B7F4}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Mohamed Badr
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; Installs for the current user without administrator rights; the user may choose all users.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesInstallIn64BitMode=x64compatible or arm64
; Matches SupportedOSPlatformVersion in the csproj.
MinVersion=10.0.14393
OutputDir=..\artifacts\installer
OutputBaseFilename=ManualDuplexPrinter-Setup-{#AppVersion}
SetupIconFile=..\src\ManualDuplexPrinter\app.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Only the build that matches the computer is installed.
Source: "{#Publish}\win-arm64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Check: IsArm64
Source: "{#Publish}\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Check: IsX64Compatible and not IsArm64
Source: "{#Publish}\win-x86\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Check: not IsX64Compatible and not IsArm64

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
