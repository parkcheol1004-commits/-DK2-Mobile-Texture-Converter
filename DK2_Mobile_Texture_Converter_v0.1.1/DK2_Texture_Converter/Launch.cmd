@echo off
cd /d "%~dp0"
if exist DK2TextureConverter.exe goto run
call Build.cmd
if errorlevel 1 goto fail
:run
start "" "%~dp0DK2TextureConverter.exe"
exit /b 0
:fail
echo Build failed. See README.md for instructions.
pause
exit /b 1
