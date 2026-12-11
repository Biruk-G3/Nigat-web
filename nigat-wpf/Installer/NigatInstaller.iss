; Optional Inno Setup 6 script to produce a classic Nigat-Setup-win-x64.exe wizard.
; Run .\build-exe.ps1 first to generate ..\dist\Nigat-Portable-win-x64\Nigat.exe.

[Setup]
AppId={{8D4F61C0-6E2A-4B53-A1E7-4F27B9B10A91}
AppName=Nigat
AppVerName=Nigat 0.1.0
AppPublisher=Nigat Studio
DefaultDirName={localappdata}\Programs\Nigat
DefaultGroupName=Nigat
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=Nigat-Setup-win-x64
SetupIconFile=..\Assets\app.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Create a &Desktop shortcut"; GroupDescription: "Additional shortcuts:"
Name: "autostart"; Description: "Launch Nigat automatically when signing into Windows"; GroupDescription: "Startup:"

[Files]
Source: "..\dist\Nigat-Portable-win-x64\Nigat.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Nigat"; Filename: "{app}\Nigat.exe"
Name: "{autodesktop}\Nigat"; Filename: "{app}\Nigat.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Nigat"; ValueData: """{app}\Nigat.exe"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\Nigat.exe"; Description: "Launch Nigat"; Flags: nowait postinstall skipifsilent
