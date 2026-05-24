@echo off
title KSDR - Kiosk Smart Document Resizer
cd /d "%~dp0"

:: Check if publish folder exists
if exist "src\KSDR\bin\Release\publish\KSDR.exe" (
    echo Starting KSDR...
    start "" "src\KSDR\bin\Release\publish\KSDR.exe"
    goto :EOF
)

if exist "src\KSDR\bin\Debug\net10.0-windows\KSDR.exe" (
    echo Starting KSDR (Debug)...
    start "" "src\KSDR\bin\Debug\net10.0-windows\KSDR.exe"
    goto :EOF
)

echo Building KSDR...
dotnet build src\KSDR\KSDR.csproj -c Debug
if %errorlevel% equ 0 (
    echo Starting KSDR...
    start "" "src\KSDR\bin\Debug\net10.0-windows\KSDR.exe"
) else (
    echo Build failed. Check errors above.
    pause
)
