@echo off
REM BedrockAG IIS Installation Script
REM Self-contained deployment - No .NET runtime installation required
REM Run this script as Administrator

setlocal

REM Configuration
set SITE_NAME=BedrockAG
set APP_POOL_NAME=BedrockAG
set INSTALL_PATH=%~dp0
set PORT=80
set HOST_NAME=

echo.
echo === BedrockAG IIS Installation ===
echo Self-contained deployment - No runtime installation needed
echo.

REM Check for administrator privileges
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: This script must be run as Administrator!
    echo Right-click and select "Run as administrator"
    pause
    exit /b 1
)

echo Step 1: Verifying prerequisites...
echo.

REM Check if IIS is installed
sc query W3SVC >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: IIS is not installed!
    echo Install IIS from Server Manager or Control Panel
    pause
    exit /b 1
)

REM Start IIS if not running
sc query W3SVC | find "RUNNING" >nul
if %errorlevel% neq 0 (
    echo   Starting IIS service...
    net start W3SVC
)
echo   IIS Service: Running

REM Verify installation files exist
if not exist "%INSTALL_PATH%BedrockAG.dll" (
    echo ERROR: BedrockAG.dll not found in %INSTALL_PATH%
    echo Please ensure all files are extracted correctly.
    pause
    exit /b 1
)
echo   Application files: Found

echo.
echo Step 2: Creating Application Pool...
echo.

REM Check if app pool exists
%windir%\system32\inetsrv\appcmd.exe list apppool "%APP_POOL_NAME%" >nul 2>&1
if %errorlevel% equ 0 (
    echo   Stopping existing App Pool '%APP_POOL_NAME%'...
    %windir%\system32\inetsrv\appcmd.exe stop apppool /apppool.name:"%APP_POOL_NAME%" >nul 2>&1
    timeout /t 2 /nobreak >nul
) else (
    echo   Creating App Pool: %APP_POOL_NAME%
    %windir%\system32\inetsrv\appcmd.exe add apppool /name:"%APP_POOL_NAME%" >nul
)

REM Configure App Pool (No Managed Code for self-contained)
%windir%\system32\inetsrv\appcmd.exe set apppool "%APP_POOL_NAME%" /managedRuntimeVersion:"" >nul
%windir%\system32\inetsrv\appcmd.exe set apppool "%APP_POOL_NAME%" /processModel.identityType:ApplicationPoolIdentity >nul
%windir%\system32\inetsrv\appcmd.exe set apppool "%APP_POOL_NAME%" /startMode:AlwaysRunning >nul
%windir%\system32\inetsrv\appcmd.exe set apppool "%APP_POOL_NAME%" /processModel.idleTimeout:00:00:00 >nul
echo   App Pool configured (No Managed Code - Self-contained)

echo.
echo Step 3: Setting folder permissions...
echo.

REM Create logs directory
if not exist "%INSTALL_PATH%logs\" mkdir "%INSTALL_PATH%logs"
echo   Created logs directory

REM Grant permissions to App Pool identity
echo   Granting permissions to IIS AppPool\%APP_POOL_NAME%...
icacls "%INSTALL_PATH%" /grant "IIS AppPool\%APP_POOL_NAME%:(OI)(CI)F" /T /Q >nul
echo   Permissions granted (Full Control for database and logs)

echo.
echo Step 4: Creating/Updating IIS Website...
echo.

REM Check if site exists
%windir%\system32\inetsrv\appcmd.exe list site "%SITE_NAME%" >nul 2>&1
if %errorlevel% equ 0 (
    echo   Stopping and removing existing site '%SITE_NAME%'...
    %windir%\system32\inetsrv\appcmd.exe stop site /site.name:"%SITE_NAME%" >nul 2>&1
    %windir%\system32\inetsrv\appcmd.exe delete site "%SITE_NAME%" >nul
    timeout /t 2 /nobreak >nul
)

REM Create website
if "%HOST_NAME%"=="" (
    %windir%\system32\inetsrv\appcmd.exe add site /name:"%SITE_NAME%" /physicalPath:"%INSTALL_PATH%" /bindings:"http/*:%PORT%:" >nul
    echo   Creating site on all IP addresses
) else (
    %windir%\system32\inetsrv\appcmd.exe add site /name:"%SITE_NAME%" /physicalPath:"%INSTALL_PATH%" /bindings:"http/*:%PORT%:%HOST_NAME%" >nul
    echo   Creating site with host header: %HOST_NAME%
)

REM Set application pool for the site
%windir%\system32\inetsrv\appcmd.exe set site "%SITE_NAME%" /[path='/'].applicationPool:"%APP_POOL_NAME%" >nul
echo   Created website: %SITE_NAME%

echo.
echo Step 5: Starting services...
echo.

REM Start App Pool and Site
%windir%\system32\inetsrv\appcmd.exe start apppool /apppool.name:"%APP_POOL_NAME%" >nul
%windir%\system32\inetsrv\appcmd.exe start site /site.name:"%SITE_NAME%" >nul

echo   App Pool started
echo   Website started

echo.
echo === Installation Complete ===
echo.
echo Website Information:
echo   Name: %SITE_NAME%
echo   Path: %INSTALL_PATH%
echo   URL:  http://localhost:%PORT%
if not "%HOST_NAME%"=="" echo   Host: %HOST_NAME%
echo.
echo Next Steps:
echo   1. Open a browser and navigate to http://localhost:%PORT%
echo   2. Complete the initial setup wizard
echo   3. Configure Active Directory settings if needed
echo.
echo TROUBLESHOOTING:
echo   - To enable detailed logs: Edit web.config and set stdoutLogEnabled='true'
echo   - Log location: %INSTALL_PATH%logs
echo   - Check Windows Event Viewer ^> Application for errors
echo   - App Pool identity: IIS AppPool\%APP_POOL_NAME%
echo.
echo To uninstall, run: uninstall.cmd
echo.
pause
