# BedrockAG IIS Installation Script
# Self-contained deployment - No .NET runtime installation required
# Run this script as Administrator

param(
    [string]$SiteName = "BedrockAG",
    [string]$AppPoolName = "BedrockAG",
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [int]$Port = 80,
    [string]$HostName = ""
)

Write-Host "=== BedrockAG IIS Installation ===" -ForegroundColor Cyan
Write-Host "Self-contained deployment - No runtime installation needed" -ForegroundColor Green
Write-Host ""

# Check if running as administrator
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "ERROR: This script must be run as Administrator!" -ForegroundColor Red
    Write-Host "Right-click PowerShell and select 'Run as Administrator'" -ForegroundColor Yellow
    exit 1
}

# Import WebAdministration module
Write-Host "Loading IIS Management Module..." -ForegroundColor Yellow
try {
    Import-Module WebAdministration -ErrorAction Stop
    Write-Host "  IIS Management Module loaded successfully" -ForegroundColor Green
} catch {
    Write-Host "ERROR: Failed to load IIS Management Module!" -ForegroundColor Red
    Write-Host "Please ensure IIS is installed. Run: 'Enable-WindowsOptionalFeature -Online -FeatureName IIS-WebServerRole'" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "Step 1: Verifying installation prerequisites..." -ForegroundColor Yellow

# Check if IIS is installed and running
$iisService = Get-Service -Name W3SVC -ErrorAction SilentlyContinue
if (-not $iisService) {
    Write-Host "ERROR: IIS is not installed!" -ForegroundColor Red
    Write-Host "Install IIS using: Enable-WindowsOptionalFeature -Online -FeatureName IIS-WebServerRole" -ForegroundColor Yellow
    exit 1
}
if ($iisService.Status -ne 'Running') {
    Write-Host "  Starting IIS service..." -ForegroundColor Yellow
    Start-Service W3SVC
}
Write-Host "  IIS Service: Running" -ForegroundColor Green

# Check if ASP.NET Core Module V2 is installed
$ancmPath = "C:\Program Files\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll"
if (-not (Test-Path $ancmPath)) {
    Write-Host "WARNING: ASP.NET Core Module V2 not detected at standard location" -ForegroundColor Yellow
    Write-Host "  This is OK for self-contained deployments on Windows Server 2016+" -ForegroundColor Yellow
    Write-Host "  If installation fails, download .NET 8 Hosting Bundle from:" -ForegroundColor Yellow
    Write-Host "  https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Yellow
} else {
    Write-Host "  ASP.NET Core Module V2: Found" -ForegroundColor Green
}

# Verify installation files exist
if (-not (Test-Path $InstallPath)) {
    Write-Host "ERROR: Installation path not found: $InstallPath" -ForegroundColor Red
    Write-Host "Please extract the deployment package to this location first." -ForegroundColor Yellow
    exit 1
}

$exePath = Join-Path $InstallPath "BedrockAG.exe"
if (-not (Test-Path $exePath)) {
    Write-Host "ERROR: BedrockAG.exe not found in $InstallPath" -ForegroundColor Red
    Write-Host "Please ensure all files are extracted correctly." -ForegroundColor Yellow
    exit 1
}
Write-Host "  Application files: Found" -ForegroundColor Green

Write-Host ""
Write-Host "Step 2: Creating Application Pool..." -ForegroundColor Yellow

# Stop existing app pool if it exists
if (Test-Path "IIS:\AppPools\$AppPoolName") {
    Write-Host "  Stopping existing App Pool '$AppPoolName'..." -ForegroundColor Yellow
    Stop-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
} else {
    # Create new App Pool
    New-WebAppPool -Name $AppPoolName | Out-Null
    Write-Host "  Created App Pool: $AppPoolName" -ForegroundColor Green
}

# Configure App Pool for self-contained deployment
# No Managed Code needed because app includes its own runtime
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "processModel.identityType" -Value "ApplicationPoolIdentity"
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "startMode" -Value "AlwaysRunning"
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "processModel.idleTimeout" -Value ([TimeSpan]::FromMinutes(0))
Write-Host "  App Pool configured (No Managed Code - Self-contained)" -ForegroundColor Green

Write-Host ""
Write-Host "Step 3: Setting folder permissions..." -ForegroundColor Yellow

# Create logs directory if it doesn't exist
$logsPath = Join-Path $InstallPath "logs"
if (-not (Test-Path $logsPath)) {
    New-Item -ItemType Directory -Path $logsPath -Force | Out-Null
    Write-Host "  Created logs directory" -ForegroundColor Green
}

# Grant permissions to App Pool identity (needs full control for database and logs)
$appPoolIdentity = "IIS AppPool\$AppPoolName"
Write-Host "  Granting permissions to $appPoolIdentity..." -ForegroundColor Yellow
icacls $InstallPath /grant "${appPoolIdentity}:(OI)(CI)F" /T /Q | Out-Null
Write-Host "  Permissions granted (Full Control for database and logs)" -ForegroundColor Green

Write-Host ""
Write-Host "Step 4: Creating/Updating IIS Website..." -ForegroundColor Yellow

# Stop and remove existing site if it exists
if (Test-Path "IIS:\Sites\$SiteName") {
    Write-Host "  Stopping and removing existing site '$SiteName'..." -ForegroundColor Yellow
    Stop-Website -Name $SiteName -ErrorAction SilentlyContinue
    Remove-Website -Name $SiteName
    Start-Sleep -Seconds 2
}

# Create binding string
if ($HostName) {
    $binding = "*:${Port}:${HostName}"
    Write-Host "  Creating site with host header: $HostName" -ForegroundColor Cyan
} else {
    $binding = "*:${Port}:"
    Write-Host "  Creating site on all IP addresses" -ForegroundColor Cyan
}

# Create website
New-Website -Name $SiteName `
            -PhysicalPath $InstallPath `
            -ApplicationPool $AppPoolName `
            -Port $Port `
            -HostHeader $HostName | Out-Null

Write-Host "  Created website: $SiteName" -ForegroundColor Green
Write-Host "  Binding: $binding" -ForegroundColor Green

Write-Host ""
Write-Host "Step 5: Starting services..." -ForegroundColor Yellow

# Start App Pool and Site
Start-WebAppPool -Name $AppPoolName
Start-Sleep -Seconds 1
Start-Website -Name $SiteName

Write-Host "  App Pool started" -ForegroundColor Green
Write-Host "  Website started" -ForegroundColor Green

Write-Host ""
Write-Host "=== Installation Complete ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Website Information:" -ForegroundColor White
Write-Host "  Name: $SiteName" -ForegroundColor Cyan
Write-Host "  Path: $InstallPath" -ForegroundColor Cyan
Write-Host "  URL:  http://localhost:$Port" -ForegroundColor Cyan
if ($HostName) {
    Write-Host "  Host: $HostName" -ForegroundColor Cyan
}
Write-Host ""
Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "  1. Open a browser and navigate to http://localhost:$Port" -ForegroundColor White
Write-Host "  2. Complete the initial setup wizard" -ForegroundColor White
Write-Host "  3. Configure Active Directory settings if needed" -ForegroundColor White
Write-Host ""
Write-Host "TROUBLESHOOTING:" -ForegroundColor Yellow
Write-Host "  - To enable detailed logs: Edit web.config and set stdoutLogEnabled='true'" -ForegroundColor Gray
Write-Host "  - Log location: $logsPath" -ForegroundColor Gray
Write-Host "  - Check Windows Event Viewer > Application for errors" -ForegroundColor Gray
Write-Host "  - App Pool identity: $appPoolIdentity" -ForegroundColor Gray
Write-Host ""
Write-Host "To uninstall, run: .\uninstall-iis.ps1" -ForegroundColor Gray
Write-Host ""
