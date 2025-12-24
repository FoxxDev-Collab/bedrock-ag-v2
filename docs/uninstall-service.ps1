# BedrockAG Windows Service Uninstallation Script
# Requires Administrator privileges

#Requires -RunAsAdministrator

$serviceName = "BedrockAG"

Write-Host "==================================" -ForegroundColor Cyan
Write-Host " BedrockAG Service Uninstallation" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

# Check if service exists
$existingService = Get-Service -Name $serviceName -ErrorAction SilentlyContinue

if (-not $existingService) {
    Write-Host "Service '$serviceName' is not installed." -ForegroundColor Yellow
    Write-Host "Nothing to uninstall." -ForegroundColor Yellow
    exit 0
}

Write-Host "Current service status: $($existingService.Status)" -ForegroundColor White
Write-Host ""

$response = Read-Host "Are you sure you want to uninstall the BedrockAG service? (Y/N)"

if ($response -ne 'Y' -and $response -ne 'y') {
    Write-Host "Uninstallation cancelled." -ForegroundColor Yellow
    exit 0
}

# Stop the service
if ($existingService.Status -eq 'Running') {
    Write-Host "Stopping service..." -ForegroundColor Yellow
    try {
        Stop-Service -Name $serviceName -Force -ErrorAction Stop
        Write-Host "Service stopped successfully." -ForegroundColor Green
        Start-Sleep -Seconds 2
    } catch {
        Write-Host "WARNING: Failed to stop service gracefully." -ForegroundColor Yellow
        Write-Host $_.Exception.Message -ForegroundColor Yellow
    }
}

# Remove the service
Write-Host "Removing service..." -ForegroundColor Yellow
try {
    sc.exe delete $serviceName
    Write-Host "Service removed successfully." -ForegroundColor Green
} catch {
    Write-Host "ERROR: Failed to remove service!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}

# Optional: Remove firewall rules (uncomment if you added them during install)
# Write-Host "Removing firewall rules..." -ForegroundColor Yellow
# Remove-NetFirewallRule -DisplayName "BedrockAG HTTPS" -ErrorAction SilentlyContinue
# Remove-NetFirewallRule -DisplayName "BedrockAG HTTP" -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "==================================" -ForegroundColor Cyan
Write-Host " Uninstallation Complete!" -ForegroundColor Green
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "IMPORTANT: Application files have NOT been deleted." -ForegroundColor Yellow
Write-Host ""
Write-Host "To preserve your data:" -ForegroundColor White
Write-Host "  - Database: compliance_tracker.db" -ForegroundColor Cyan
Write-Host "  - Configuration: appsettings.json" -ForegroundColor Cyan
Write-Host "  - Logs: logs/ directory (if configured)" -ForegroundColor Cyan
Write-Host ""
Write-Host "You can reinstall the service by running:" -ForegroundColor White
Write-Host "  .\install-service.ps1" -ForegroundColor Cyan
Write-Host ""
