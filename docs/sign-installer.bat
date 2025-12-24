@echo off
REM Sign BedrockAG MSI Installer with Self-Signed Certificate

echo ====================================
echo  Sign BedrockAG Installer
echo ====================================
echo.

REM Check if MSI exists
if not exist "Installer\BedrockAG-Setup.msi" (
    echo ERROR: BedrockAG-Setup.msi not found!
    echo Please build the installer first using publish.bat
    echo.
    pause
    exit /b 1
)

REM Check if certificate exists
if not exist "Installer\BedrockAG-CodeSigning.pfx" (
    echo ERROR: Code signing certificate not found!
    echo.
    echo Please run: Installer\create-self-signed-cert.ps1
    echo.
    pause
    exit /b 1
)

REM Check if signtool is available
where signtool.exe >nul 2>nul
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: signtool.exe not found!
    echo.
    echo Please install Windows SDK:
    echo   https://developer.microsoft.com/en-us/windows/downloads/windows-sdk/
    echo.
    echo Or add signtool.exe to your PATH
    echo Common locations:
    echo   C:\Program Files (x86)\Windows Kits\10\bin\10.0.xxxxx.0\x64\
    echo.
    pause
    exit /b 1
)

echo Signing BedrockAG-Setup.msi...
echo.

REM Sign the MSI
REM Note: Using /t timestamp server - remove if air-gapped with no internet
signtool sign /f "Installer\BedrockAG-CodeSigning.pfx" /p "BedrockAG2025!" /fd SHA256 /d "BedrockAG Compliance Tracker" /du "https://bedrockag.com" /t http://timestamp.digicert.com "Installer\BedrockAG-Setup.msi"

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo WARNING: Signing failed!
    echo.
    echo If you're in an air-gapped environment, try signing without timestamp:
    echo   signtool sign /f "Installer\BedrockAG-CodeSigning.pfx" /p "BedrockAG2025!" /fd SHA256 /d "BedrockAG Compliance Tracker" "Installer\BedrockAG-Setup.msi"
    echo.
    pause
    exit /b 1
)

echo.
echo ====================================
echo  Signing Complete!
echo ====================================
echo.

REM Verify the signature
echo Verifying signature...
signtool verify /pa /v "Installer\BedrockAG-Setup.msi"

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Signature verified successfully!
    echo.
    echo Signed installer: Installer\BedrockAG-Setup.msi
    echo.
    echo NEXT STEPS:
    echo.
    echo 1. Test the signed installer on a clean machine
    echo.
    echo 2. To trust the certificate on target machines:
    echo    - Copy Installer\BedrockAG-CodeSigning.cer to target
    echo    - Install certificate to Trusted Root + Trusted Publishers
    echo    - See Installer\CERTIFICATE_README.txt for instructions
    echo.
    echo 3. Deploy the signed MSI to your servers
    echo.
) else (
    echo.
    echo WARNING: Signature verification failed!
    echo The MSI is signed but may not be trusted on other machines.
    echo.
    echo To make it trusted, install BedrockAG-CodeSigning.cer to:
    echo   - Trusted Root Certification Authorities
    echo   - Trusted Publishers
    echo.
)

pause
