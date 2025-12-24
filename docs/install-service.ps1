# BedrockAG Windows Service Installation Script
# Requires Administrator privileges

#Requires -RunAsAdministrator

$serviceName = "BedrockAG"
$displayName = "Bedrock AG Compliance Tracker"
$description = "Cybersecurity Compliance Tracking System for Air-Gapped Environments"

# Get the directory where this script is located
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath = Join-Path $scriptPath "BedrockAG.exe"

Write-Host "==================================" -ForegroundColor Cyan
Write-Host " BedrockAG Service Installation" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

# Check if executable exists
if (-not (Test-Path $exePath)) {
    Write-Host "ERROR: BedrockAG.exe not found in current directory!" -ForegroundColor Red
    Write-Host "Expected path: $exePath" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Please ensure you have:" -ForegroundColor Yellow
    Write-Host "  1. Published the application (run publish.bat)" -ForegroundColor Yellow
    Write-Host "  2. Copied all files to the deployment directory" -ForegroundColor Yellow
    exit 1
}

# Check if service already exists
$existingService = Get-Service -Name $serviceName -ErrorAction SilentlyContinue

if ($existingService) {
    Write-Host "Service '$serviceName' already exists!" -ForegroundColor Yellow
    Write-Host ""
    $response = Read-Host "Do you want to reinstall? This will stop and remove the existing service. (Y/N)"

    if ($response -eq 'Y' -or $response -eq 'y') {
        Write-Host "Stopping existing service..." -ForegroundColor Yellow
        Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2

        Write-Host "Removing existing service..." -ForegroundColor Yellow
        sc.exe delete $serviceName
        Start-Sleep -Seconds 2
    } else {
        Write-Host "Installation cancelled." -ForegroundColor Yellow
        exit 0
    }
}

# Create the service
Write-Host "Creating Windows Service..." -ForegroundColor Green
try {
    New-Service -Name $serviceName `
                -BinaryPathName $exePath `
                -DisplayName $displayName `
                -Description $description `
                -StartupType Automatic `
                -ErrorAction Stop

    Write-Host "Service created successfully!" -ForegroundColor Green
} catch {
    Write-Host "ERROR: Failed to create service!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}

# Configure service recovery options (restart on failure)
Write-Host "Configuring service recovery options..." -ForegroundColor Green
sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000

# Configure firewall rules (optional - uncomment if needed)
# Write-Host "Configuring firewall rules..." -ForegroundColor Green
# New-NetFirewallRule -DisplayName "BedrockAG HTTPS" -Direction Inbound -LocalPort 5001 -Protocol TCP -Action Allow -ErrorAction SilentlyContinue
# New-NetFirewallRule -DisplayName "BedrockAG HTTP" -Direction Inbound -LocalPort 5000 -Protocol TCP -Action Allow -ErrorAction SilentlyContinue

# Start the service
Write-Host "Starting service..." -ForegroundColor Green
Start-Service -Name $serviceName

# Wait a moment and check status
Start-Sleep -Seconds 3
$serviceStatus = Get-Service -Name $serviceName

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan
Write-Host " Installation Complete!" -ForegroundColor Green
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Service Name:    $serviceName" -ForegroundColor White
Write-Host "Service Status:  $($serviceStatus.Status)" -ForegroundColor $(if ($serviceStatus.Status -eq 'Running') { 'Green' } else { 'Red' })
Write-Host "Startup Type:    Automatic" -ForegroundColor White
Write-Host ""
Write-Host "Application URLs:" -ForegroundColor White
Write-Host "  HTTPS: https://localhost:5001" -ForegroundColor Cyan
Write-Host "  HTTP:  http://localhost:5000" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "  1. Open a web browser" -ForegroundColor White
Write-Host "  2. Navigate to https://localhost:5001" -ForegroundColor White
Write-Host "  3. Complete the first-time setup wizard" -ForegroundColor White
Write-Host ""
Write-Host "Service Management Commands:" -ForegroundColor Yellow
Write-Host "  Start:   Start-Service $serviceName" -ForegroundColor White
Write-Host "  Stop:    Stop-Service $serviceName" -ForegroundColor White
Write-Host "  Restart: Restart-Service $serviceName" -ForegroundColor White
Write-Host "  Status:  Get-Service $serviceName" -ForegroundColor White
Write-Host ""
Write-Host "To uninstall, run: .\uninstall-service.ps1" -ForegroundColor Yellow
Write-Host ""
