@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto no_compiler
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:DK2TextureConverter.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\Main.cs src\Codec.cs
if errorlevel 1 exit /b 1
echo Built DK2TextureConverter.exe
exit /b 0
:no_compiler
echo .NET Framework C# compiler not found.
echo Install .NET Framework 4.8, or open DK2TextureConverter.csproj using Visual Studio with .NET 8 desktop development.
exit /b 1
