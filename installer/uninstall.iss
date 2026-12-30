; Деинсталлятор, который лежит рядом с установщиком. Сам ничего не ставит и не удаляет:
; находит установленную игру и запускает её собственное удаление
#include "common.iss"

[Setup]
AppName=Удаление {#Name}
AppVersion={#Version}
AppPublisher=Aleksandrazt
VersionInfoVersion={#Version}
PrivilegesRequired=lowest
CreateAppDir=no
Uninstallable=no
SetupIconFile=..\src\Game\icon.ico
Compression=lzma2
OutputDir={#Output}
OutputBaseFilename=Удалить

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Code]
function InitializeSetup: Boolean;
var
  Command, Options: String;
  Code: Integer;
begin
  Result := False;
  if not RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#Id}}_is1',
    'UninstallString', Command) then
  begin
    SuppressibleMsgBox('{#Name} на этом компьютере не установлена, удалять нечего.', mbInformation, MB_OK, IDOK);
    Exit;
  end;
  if WizardSilent then
    Options := '/VERYSILENT /SUPPRESSMSGBOXES';
  if not Exec(RemoveQuotes(Command), Options, '', SW_SHOW, ewWaitUntilTerminated, Code) then
    SuppressibleMsgBox('Не получилось запустить удаление. Откройте «Параметры» → «Приложения» и удалите игру там.',
      mbError, MB_OK, IDOK);
end;
