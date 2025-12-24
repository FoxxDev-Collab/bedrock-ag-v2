# BedrockAG IIS Uninstallation Script
# Run this script as Administrator

param(
    [string]$SiteName = "BedrockAG",
    [string]$AppPoolName = "BedrockAG",
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [switch]$RemoveFiles = $false,
    [switch]$BackupDatabase = $true
)

Write-Host "=== BedrockAG IIS Uninstallation ===" -ForegroundColor Cyan
Write-Host ""

# Check if running as administrator
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "ERROR: This script must be run as Administrator!" -ForegroundColor Red
    exit 1
}

# Import WebAdministration module
Import-Module WebAdministration -ErrorAction Stop

Write-Host "Step 1: Backing up database..." -ForegroundColor Yellow
if ($BackupDatabase -and (Test-Path $InstallPath)) {
    $dbPath = Join-Path $InstallPath "bedrock.db"
    if (Test-Path $dbPath) {
        $backupPath = Join-Path $env:USERPROFILE "Desktop\bedrock.db.backup"
        Copy-Item $dbPath $backupPath -Force
        Write-Host "  Database backed up to: $backupPath" -ForegroundColor Green
    } else {
        Write-Host "  No database found to backup" -ForegroundColor Gray
    }
} else {
    Write-Host "  Skipping database backup" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Step 2: Stopping and removing website..." -ForegroundColor Yellow
if (Test-Path "IIS:\Sites\$SiteName") {
    Stop-Website -Name $SiteName -ErrorAction SilentlyContinue
    Remove-Website -Name $SiteName
    Write-Host "  Website removed: $SiteName" -ForegroundColor Green
} else {
    Write-Host "  Website not found: $SiteName" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Step 3: Stopping and removing application pool..." -ForegroundColor Yellow
if (Test-Path "IIS:\AppPools\$AppPoolName") {
    Stop-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
    Remove-WebAppPool -Name $AppPoolName
    Write-Host "  App Pool removed: $AppPoolName" -ForegroundColor Green
} else {
    Write-Host "  App Pool not found: $AppPoolName" -ForegroundColor Gray
}

if ($RemoveFiles) {
    Write-Host ""
    Write-Host "Step 4: Removing application files..." -ForegroundColor Yellow
    if (Test-Path $InstallPath) {
        Remove-Item -Path $InstallPath -Recurse -Force
        Write-Host "  Files removed from: $InstallPath" -ForegroundColor Green
    } else {
        Write-Host "  Install path not found: $InstallPath" -ForegroundColor Gray
    }
} else {
    Write-Host ""
    Write-Host "Step 4: Preserving application files..." -ForegroundColor Yellow
    Write-Host "  Files kept at: $InstallPath" -ForegroundColor Cyan
    Write-Host "  To remove files, run: .\uninstall-iis.ps1 -RemoveFiles" -ForegroundColor Gray
}

Write-Host ""
Write-Host "=== Uninstallation Complete ===" -ForegroundColor Cyan
Write-Host ""
