@echo off
REM BedrockAG - Simple Startup Script
REM Just run this as Administrator to start the application

echo ====================================
echo  Starting BedrockAG
echo ====================================
echo.
echo Application will be available at:
echo   HTTPS: https://localhost:5001
echo   HTTP:  http://localhost:5000
echo.
echo Press Ctrl+C to stop the application
echo.
echo ====================================
echo.

REM Run the application
BedrockAG.exe

pause
