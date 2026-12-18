#define Product "Performeter"
#define Version GetVersionNumbersString(PublishDir + "\Performeter.exe")

[Setup]
AppId={{B11D66BA-8484-4CE3-BB32-2704EEC9CE50}
AppName={#Product}
AppVersion={#Version}
VersionInfoVersion={#Version}
DefaultDirName={localappdata}\Programs\Performeter
DefaultGroupName={#Product}
AllowNoIcons=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
OutputDir=..\artifacts
OutputBaseFilename=Performeter-Setup-win-x64
UninstallDisplayIcon={app}\Performeter.exe
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Performeter"; Filename: "{app}\Performeter.exe"
Name: "{autodesktop}\Performeter"; Filename: "{app}\Performeter.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Performeter.exe"; Description: "Launch Performeter"; Flags: nowait postinstall skipifsilent
