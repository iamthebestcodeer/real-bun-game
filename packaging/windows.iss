[Setup]
AppId=iamthebestcodeer.BunRun
AppName=Bun Run
AppVersion={#GameVersion}
AppPublisher=iamthebestcodeer
AppPublisherURL=https://github.com/iamthebestcodeer/real-bun-game
DefaultDirName={localappdata}\Programs\Bun Run
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=bunrun.ico
UninstallDisplayIcon={app}\bunrun.ico
OutputDir=..\dist
OutputBaseFilename=BunRun-win-x64-setup
Compression=lzma2
SolidCompression=yes

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; Flags: unchecked

[Files]
Source: "..\dist\BunRun\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "bunrun.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Bun Run"; Filename: "{app}\BunRun.exe"; WorkingDir: "{app}"; IconFilename: "{app}\bunrun.ico"
Name: "{userdesktop}\Bun Run"; Filename: "{app}\BunRun.exe"; WorkingDir: "{app}"; IconFilename: "{app}\bunrun.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\BunRun.exe"; Description: "Launch Bun Run"; Flags: nowait postinstall skipifsilent
