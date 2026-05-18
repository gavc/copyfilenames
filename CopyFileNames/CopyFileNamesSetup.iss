; Inno Setup Script for CopyFileNames
#define MyAppExeName "CopyFileNames.exe"
#define MyAppVersion GetVersionNumbersString("bin\Release\publish\" + MyAppExeName)

; Strip trailing .0 if present (e.g., 1.0.2.0 -> 1.0.2)
#define PublicVersion() \
  Len(MyAppVersion) > 2 && Copy(MyAppVersion, Len(MyAppVersion) - 1, 2) == ".0" ? Copy(MyAppVersion, 1, Len(MyAppVersion) - 2) : MyAppVersion

[Setup]
AppId={{C6D2E8B1-4A5F-4B6E-B7D2-F8E3A9C1D2E4}
AppName=CopyFileNames
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\CopyFileNames
DefaultGroupName=CopyFileNames
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
UsePreviousTasks=yes
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename=copyfilenames_setup_{#PublicVersion}

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "Additional icons:"; Flags: unchecked
Name: "sendto"; Description: "Add to 'Send To' menu (Best for multiple files)"; GroupDescription: "Context Menu Options:";
Name: "classiccontext"; Description: "Add to Classic Right-Click menu"; GroupDescription: "Context Menu Options:";

[Files]
Source: "bin\Release\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "rename.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Copy File Names"; FileName: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,CopyFileNames}"; FileName: "{uninstallexe}"
Name: "{commondesktop}\Copy File Names"; FileName: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{usersendto}\Copy File Names"; FileName: "{app}\{#MyAppExeName}"; IconFilename: "{app}\rename.ico"; Tasks: sendto

[Registry]
; Context Menu for Files
Root: HKCR; Subkey: "*\shell\CopyFileNames"; ValueType: string; ValueData: "Copy File Name(s)"; Flags: uninsdeletekey; Tasks: classiccontext
Root: HKCR; Subkey: "*\shell\CopyFileNames"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyAppExeName}"; Tasks: classiccontext
Root: HKCR; Subkey: "*\shell\CopyFileNames"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Tasks: classiccontext
Root: HKCR; Subkey: "*\shell\CopyFileNames\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" %*"; Tasks: classiccontext

; Context Menu for Folders
Root: HKCR; Subkey: "Directory\shell\CopyFileNames"; ValueType: string; ValueData: "Copy File Name(s)"; Flags: uninsdeletekey; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNames"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyAppExeName}"; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNames"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNames\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" %*"; Tasks: classiccontext

; Shift-only recursive context menu for folders
Root: HKCR; Subkey: "Directory\shell\CopyFileNamesRecursive"; ValueType: string; ValueData: "Copy File Name(s) Recursively"; Flags: uninsdeletekey; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNamesRecursive"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyAppExeName}"; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNamesRecursive"; ValueType: string; ValueName: "Extended"; ValueData: ""; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNamesRecursive"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Tasks: classiccontext
Root: HKCR; Subkey: "Directory\shell\CopyFileNamesRecursive\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" --recursive %*"; Tasks: classiccontext

[Run]
Description: "{cm:LaunchProgram,CopyFileNames}"; Flags: nowait postinstall skipifsilent unchecked; FileName: "{app}\{#MyAppExeName}"
