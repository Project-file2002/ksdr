@echo off
title KSDR - Build & Deploy
cd /d "%~dp0"

echo =====================================
echo KSDR - Build and Deploy Script
echo =====================================
echo.

:: Step 1: Publish single-file self-contained exe
echo [1/3] Publishing KSDR (Release, single-file, self-contained)...
dotnet publish src\KSDR\KSDR.csproj -c Release -r win-x64 --self-contained true -o src\KSDR\bin\Release\publish 2>&1

if %errorlevel% neq 0 (
    echo [ERROR] Publish failed!
    pause
    exit /b 1
)
echo OK - Published to src\KSDR\bin\Release\publish\
echo.

:: Step 2: Create deploy zip (includes .exe + cascade XML)
echo [2/3] Creating deploy zip...
set ZIP_NAME=KSDR_v1.0.zip
set ZIP_PATH=%~dp0%ZIP_NAME%

if exist "%ZIP_PATH%" del "%ZIP_PATH%"

powershell -Command "Compress-Archive -Path 'src\KSDR\bin\Release\publish\*' -DestinationPath '%ZIP_PATH%' -Force"

if exist "%ZIP_PATH%" (
    for %%I in ("%ZIP_PATH%") do echo OK - Created %ZIP_NAME% (%%~zI bytes)
) else (
    echo [WARN] Zip not created. Try manual zip of 'publish' folder.
)
echo.

:: Step 3: Show log location
echo [3/3] Log files location:
echo   %%LOCALAPPDATA%%\KSDR\logs\
echo.
echo =====================================
echo Build complete!
echo To deploy: Unzip %ZIP_NAME% on target machine and run KSDR.exe
echo No .NET runtime needed.
echo =====================================
echo.
pause
