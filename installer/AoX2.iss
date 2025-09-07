#define MyAppName "AoX2"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "defendeuw"
#define MyAppExeName "AoXClient.exe"

[Setup]
AppId={{A0C0B3C2-1D49-4A19-9A16-FA3B8B0F7A01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={pf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=out
OutputBaseFilename=AoX2-Setup
Compression=lzma
SolidCompression=yes

[Files]
Source: "out\publish\*"; DestDir: "{app}"; Flags: recursesubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
