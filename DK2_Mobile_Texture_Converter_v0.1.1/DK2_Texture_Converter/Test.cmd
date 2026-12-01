@echo off
cd /d "%~dp0"
call Build.cmd
if errorlevel 1 goto fail
start "" /wait "%~dp0DK2TextureConverter.exe" --self-test
set "RESULT=%ERRORLEVEL%"
if exist self-test.txt type self-test.txt
if not "%RESULT%"=="0" goto fail
pause
exit /b 0
:fail
echo Test or build failed.
pause
exit /b 1
