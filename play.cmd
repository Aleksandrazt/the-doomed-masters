@echo off
rem Собирает и запускает игру. Другой путь к Godot можно задать переменной GODOT
chcp 65001 >nul
cd /d "%~dp0"
if not defined GODOT set "GODOT=%USERPROFILE%\Godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe"
if not exist "%GODOT%" (echo Не найден Godot: %GODOT% & pause & exit /b 1)
dotnet build src\Game\Game.csproj -v q --nologo || (pause & exit /b 1)
"%GODOT%" --headless --path src\Game --import >nul 2>nul
start "" "%GODOT%" --path src\Game %*
