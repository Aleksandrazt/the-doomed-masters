; Установщик для Windows. Собирает его scripts/build_game.py: он передаёт версию и папки
#ifndef Version
  #error Запускайте scripts/build_game.py, а не этот файл
#endif

#define Name "The Doomed Masters"
#define Program "TheDoomedMasters.exe"

[Setup]
; Этот номер узнаёт прежнюю установку при обновлении, менять его нельзя
AppId={{7B0C8E4E-3C1B-4B52-9C55-6E0F3B2A9D41}
AppName={#Name}
AppVersion={#Version}
AppPublisher=Aleksandrazt
AppPublisherURL=https://github.com/Aleksandrazt/the-doomed-masters
VersionInfoVersion={#Version}
; Ставится для текущего пользователя, поэтому права администратора не нужны
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#Name}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\Game\icon.ico
UninstallDisplayIcon={app}\{#Program}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir={#Output}
OutputBaseFilename=TheDoomedMasters-{#Version}-setup
CloseApplications=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; В новой версии набор библиотек может быть другим, старые не должны остаться рядом
Type: filesandordirs; Name: "{app}\data_Game_windows_x86_64"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\{#Program}"
Name: "{autodesktop}\{#Name}"; Filename: "{app}\{#Program}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Program}"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: nowait postinstall skipifsilent
