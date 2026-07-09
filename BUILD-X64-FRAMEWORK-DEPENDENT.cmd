@echo off
setlocal EnableExtensions
cd /d "%~dp0"

echo.
echo ============================================================
echo   WinMouseFix x64 framework-dependent publisher
echo   Small EXE - Microsoft .NET 8 Desktop Runtime required
echo ============================================================
echo.

where dotnet.exe >nul 2>&1
if errorlevel 1 goto :NO_DOTNET

dotnet --list-sdks | findstr /R /B "8\." >nul 2>&1
if errorlevel 1 goto :NO_SDK8

set "OUT=%~dp0dist\Windows-x64-Framework-Dependent"

if exist "%OUT%" rmdir /S /Q "%OUT%"
mkdir "%OUT%"
if errorlevel 1 goto :FAILED

echo Publishing WinMouseFix for Windows x64...
dotnet publish "%~dp0WinMouseFix.csproj" -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false -o "%OUT%"
if errorlevel 1 goto :FAILED

if not exist "%OUT%\WinMouseFix.exe" (
    echo ERROR: WinMouseFix.exe was not created.
    goto :FAILED
)

copy /Y "%~dp0USER-INSTALLATION-GUIDE.txt" "%OUT%\USER-INSTALLATION-GUIDE.txt" >nul
copy /Y "%~dp0CHECK-DOTNET-8-DESKTOP-RUNTIME.cmd" "%OUT%\CHECK-DOTNET-8-DESKTOP-RUNTIME.cmd" >nul
copy /Y "%~dp0DOWNLOAD-DOTNET-8-DESKTOP-RUNTIME.url" "%OUT%\DOWNLOAD-DOTNET-8-DESKTOP-RUNTIME.url" >nul
copy /Y "%~dp0INSTALL-FIRST-x64.txt" "%OUT%\INSTALL-FIRST.txt" >nul

where certutil.exe >nul 2>&1
if not errorlevel 1 certutil -hashfile "%OUT%\WinMouseFix.exe" SHA256 > "%OUT%\SHA256.txt"

echo.
echo BUILD COMPLETE.
echo.
echo Finished application:
echo %OUT%\WinMouseFix.exe
echo.
echo Give users the COMPLETE contents of this folder:
echo %OUT%
echo.
echo The destination computer must install Microsoft .NET 8 Desktop Runtime x64.
echo.
explorer "%OUT%"
pause
exit /b 0

:NO_DOTNET
echo ERROR: The dotnet command was not found.
echo Install the .NET 8 SDK on this BUILD computer and try again.
goto :FAILED

:NO_SDK8
echo ERROR: .NET SDK 8.x was not found on this BUILD computer.
echo The Desktop Runtime alone cannot build the application.
goto :FAILED

:FAILED
echo.
echo BUILD FAILED.
echo No Windows drivers or system settings were changed.
echo.
pause
exit /b 1
