@echo off
REM Launch the built Gothic Lockpick overlay (C# WebView2 app).
REM Build it first with build.ps1 if the exe is missing.
cd /d "%~dp0"
set EXE=app\bin\Release\net10.0-windows\win-x64\publish\Lockpick.exe
if exist "%EXE%" (
    start "" "%EXE%"
) else (
    echo Lockpick.exe not found. Building it now...
    powershell -ExecutionPolicy Bypass -File "%~dp0build.ps1"
    if exist "%EXE%" start "" "%EXE%"
)
