@echo off
REM BedrockAG IIS Uninstallation Script
REM Run this script as Administrator

setlocal

REM Configuration
set SITE_NAME=BedrockAG
set APP_POOL_NAME=BedrockAG
set INSTALL_PATH=%~dp0

echo.
echo === BedrockAG IIS Uninstallation ===
echo.

REM Check for administrator privileges
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: This script must be run as Administrator!
    echo Right-click and select "Run as administrator"
    pause
    exit /b 1
)

echo Step 1: Backing up database...
if exist "%INSTALL_PATH%bedrock.db" (
    set BACKUP_FILE=%USERPROFILE%\Desktop\bedrock.db.backup
    copy "%INSTALL_PATH%bedrock.db" "%BACKUP_FILE%" >nul 2>&1
    if %errorlevel% equ 0 (
        echo   Database backed up to: %BACKUP_FILE%
    ) else (
        echo   Warning: Could not backup database
    )
) else (
    echo   No database found to backup
)

echo.
echo Step 2: Stopping and removing website...

REM Check if site exists and remove it
%windir%\system32\inetsrv\appcmd.exe list site "%SITE_NAME%" >nul 2>&1
if %errorlevel% equ 0 (
    %windir%\system32\inetsrv\appcmd.exe stop site /site.name:"%SITE_NAME%" >nul 2>&1
    %windir%\system32\inetsrv\appcmd.exe delete site "%SITE_NAME%" >nul
    echo   Website removed: %SITE_NAME%
) else (
    echo   Website not found: %SITE_NAME%
)

echo.
echo Step 3: Stopping and removing application pool...

REM Check if app pool exists and remove it
%windir%\system32\inetsrv\appcmd.exe list apppool "%APP_POOL_NAME%" >nul 2>&1
if %errorlevel% equ 0 (
    %windir%\system32\inetsrv\appcmd.exe stop apppool /apppool.name:"%APP_POOL_NAME%" >nul 2>&1
    timeout /t 2 /nobreak >nul
    %windir%\system32\inetsrv\appcmd.exe delete apppool "%APP_POOL_NAME%" >nul
    echo   App Pool removed: %APP_POOL_NAME%
) else (
    echo   App Pool not found: %APP_POOL_NAME%
)

echo.
echo Step 4: Application files preserved
echo   Files kept at: %INSTALL_PATH%
echo   To remove files manually, delete the installation folder
echo.
echo === Uninstallation Complete ===
echo.
pause
