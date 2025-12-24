@echo off
REM BedrockAG Single-File Publish Script
REM Builds a self-contained single executable for Windows Server deployment

echo ====================================
echo  BedrockAG Single-File Publisher
echo ====================================
echo.

REM Clean previous builds
echo [1/4] Cleaning previous builds...
if exist "bin\Release\net9.0\win-x64\publish" (
    rmdir /s /q "bin\Release\net9.0\win-x64\publish"
)
echo Done.
echo.

REM Restore dependencies
echo [2/4] Restoring NuGet packages...
dotnet restore
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Failed to restore packages!
    pause
    exit /b 1
)
echo Done.
echo.

REM Build and publish
echo [3/4] Building single-file executable...
echo This may take a few minutes...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Build failed!
    pause
    exit /b 1
)
echo Done.
echo.

REM Copy deployment files
echo [4/4] Preparing deployment package...
set PUBLISH_DIR=bin\Release\net9.0\win-x64\publish
set DEPLOY_DIR=deploy

if exist "%DEPLOY_DIR%" (
    rmdir /s /q "%DEPLOY_DIR%"
)
mkdir "%DEPLOY_DIR%"

REM Copy executable and essential files
copy "%PUBLISH_DIR%\BedrockAG.exe" "%DEPLOY_DIR%\" >nul
copy "%PUBLISH_DIR%\appsettings.json" "%DEPLOY_DIR%\" >nul
copy "appsettings.Production.json" "%DEPLOY_DIR%\" >nul 2>nul

REM Copy static files (wwwroot)
xcopy "%PUBLISH_DIR%\wwwroot" "%DEPLOY_DIR%\wwwroot\" /E /I /Q >nul

REM Copy installation scripts
copy "install-service.ps1" "%DEPLOY_DIR%\" >nul
copy "uninstall-service.ps1" "%DEPLOY_DIR%\" >nul

REM Copy documentation
copy "DEPLOYMENT.md" "%DEPLOY_DIR%\" >nul 2>nul
copy "SECURITY_TODO.md" "%DEPLOY_DIR%\" >nul 2>nul

echo Done.
echo.

REM Get file size
for %%A in ("%DEPLOY_DIR%\BedrockAG.exe") do set SIZE=%%~zA
set /a SIZE_MB=%SIZE% / 1048576

echo ====================================
echo  Build Complete!
echo ====================================
echo.
echo Deployment package location:
echo   %CD%\%DEPLOY_DIR%\
echo.
echo Package contents:
echo   - BedrockAG.exe           (~%SIZE_MB% MB)
echo   - appsettings.json
echo   - appsettings.Production.json
echo   - wwwroot\                (static files)
echo   - install-service.ps1
echo   - uninstall-service.ps1
echo   - Documentation files
echo.
echo Next steps:
echo   1. Copy the entire 'deploy' folder to your target server
echo   2. On the target server, open PowerShell as Administrator
echo   3. Navigate to the deploy folder
echo   4. Run: .\install-service.ps1
echo.
echo For air-gapped deployment:
echo   - Copy 'deploy' folder to USB drive
echo   - Transfer to air-gapped machine
echo   - Follow installation steps above
echo.
echo.
echo ====================================
echo  Building MSI Installer (Optional)
echo ====================================
echo.
set /p BUILD_MSI="Do you want to build the MSI installer? (Y/N): "
if /I "%BUILD_MSI%"=="Y" (
    echo.
    echo Building MSI installer with WiX v6...
    cd Installer
    call build-msi-v6.bat
    if %ERRORLEVEL% EQU 0 (
        echo.
        echo Installer copied to deploy folder
        copy "BedrockAG-Setup.msi" "..\deploy\" >nul 2>nul
    ) else (
        echo.
        echo ERROR: MSI build failed!
        echo Please ensure WiX v6 is installed: dotnet tool install --global wix
    )
    cd ..
)
echo.
pause
