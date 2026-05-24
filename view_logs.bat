@echo off
title KSDR - Log Viewer
cd /d "%~dp0"

set LOG_DIR=%LOCALAPPDATA%\KSDR\logs

if not exist "%LOG_DIR%" (
    echo No logs found. Run KSDR first.
    pause
    exit /b 1
)

echo =====================================
echo KSDR - Recent Log Files
echo =====================================
echo.

dir /b /o-d "%LOG_DIR%\*.log" 2>nul | findstr /r ".*" >nul
if %errorlevel% neq 0 (
    echo No log files found.
    pause
    exit /b 1
)

echo Select a log file to view:
echo.
setlocal enabledelayedexpansion
set count=0
for /f "delims=" %%f in ('dir /b /o-d "%LOG_DIR%\*.log"') do (
    set /a count+=1
    set "file!count!=%%f"
    echo [!count!] %%f
)
echo.

set /p choice="Enter number (or 0 to exit): "
if "%choice%"=="0" exit /b 0

set "selected=!file%choice%!"
if "%selected%"=="" (
    echo Invalid choice.
    pause
    exit /b 1
)

echo.
echo =====================================
echo Viewing: %selected%
echo =====================================
type "%LOG_DIR%\%selected%"
echo.
pause
