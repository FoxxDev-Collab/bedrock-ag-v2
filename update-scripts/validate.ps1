<#
.SYNOPSIS
    Pre-update validation script for BedrockAG IIS deployment

.DESCRIPTION
    Validates system state before applying updates to ensure safe deployment.
    Checks app pool status, database accessibility, disk space, and permissions.

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER AppPoolName
    IIS Application Pool name (default: BedrockAG)

.EXAMPLE
    .\validate.ps1
    .\validate.ps1 -InstallPath "C:\inetpub\wwwroot\BedrockAG" -AppPoolName "BedrockAG"

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible
#>

param(
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [string]$AppPoolName = "BedrockAG"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "   BedrockAG Pre-Update Validation" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$validationPassed = $true

# Check 1: Administrator privileges
Write-Host "[1/7] Checking administrator privileges..." -ForegroundColor Cyan
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$isAdmin = $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if ($isAdmin) {
    Write-Host "  ✓ Running as Administrator" -ForegroundColor Green
} else {
    Write-Host "  ✗ Must run as Administrator!" -ForegroundColor Red
    $validationPassed = $false
}

# Check 2: IIS Module availability
Write-Host "[2/7] Checking IIS PowerShell module..." -ForegroundColor Cyan
$iisModule = Get-Module -ListAvailable -Name WebAdministration

if ($iisModule) {
    Import-Module WebAdministration -ErrorAction SilentlyContinue
    Write-Host "  ✓ IIS PowerShell module available" -ForegroundColor Green
} else {
    Write-Host "  ✗ IIS PowerShell module not found!" -ForegroundColor Red
    $validationPassed = $false
}

# Check 3: App Pool exists
Write-Host "[3/7] Checking IIS Application Pool..." -ForegroundColor Cyan
try {
    $appPool = Get-Item "IIS:\AppPools\$AppPoolName" -ErrorAction Stop
    Write-Host "  ✓ App Pool '$AppPoolName' exists" -ForegroundColor Green

    $appPoolState = (Get-WebAppPoolState -Name $AppPoolName).Value
    Write-Host "    Current state: $appPoolState" -ForegroundColor Gray
} catch {
    Write-Host "  ✗ App Pool '$AppPoolName' not found!" -ForegroundColor Red
    $validationPassed = $false
}

# Check 4: Installation path exists
Write-Host "[4/7] Checking installation path..." -ForegroundColor Cyan
if (Test-Path $InstallPath) {
    Write-Host "  ✓ Installation path exists: $InstallPath" -ForegroundColor Green

    # Check for critical files
    $criticalFiles = @("BedrockAG.dll", "BedrockAG.exe", "web.config")
    $missingFiles = @()

    foreach ($file in $criticalFiles) {
        if (-not (Test-Path (Join-Path $InstallPath $file))) {
            $missingFiles += $file
        }
    }

    if ($missingFiles.Count -gt 0) {
        Write-Host "  ⚠ Missing critical files: $($missingFiles -join ', ')" -ForegroundColor Yellow
    }
} else {
    Write-Host "  ✗ Installation path not found: $InstallPath" -ForegroundColor Red
    $validationPassed = $false
}

# Check 5: Database exists and is accessible
Write-Host "[5/7] Checking database..." -ForegroundColor Cyan
$dbPath = Join-Path $InstallPath "compliance_tracker.db"

if (Test-Path $dbPath) {
    $db = Get-Item $dbPath
    $dbSizeMB = [math]::Round($db.Length / 1MB, 2)
    Write-Host "  ✓ Database found: compliance_tracker.db ($dbSizeMB MB)" -ForegroundColor Green

    # Check if database is locked
    try {
        $stream = [System.IO.File]::Open($dbPath, 'Open', 'Read', 'None')
        $stream.Close()
        Write-Host "    Database is accessible (not locked)" -ForegroundColor Gray
    } catch {
        Write-Host "  ⚠ Database may be locked (app pool is running)" -ForegroundColor Yellow
        Write-Host "    This is normal - will be handled during update" -ForegroundColor Gray
    }

    # Check for SQLite WAL files
    $walFile = "$dbPath-wal"
    $shmFile = "$dbPath-shm"
    if ((Test-Path $walFile) -or (Test-Path $shmFile)) {
        Write-Host "    SQLite WAL mode detected (write-ahead logging)" -ForegroundColor Gray
    }
} else {
    Write-Host "  ✗ Database not found: $dbPath" -ForegroundColor Red
    $validationPassed = $false
}

# Check 6: Disk space
Write-Host "[6/7] Checking disk space..." -ForegroundColor Cyan
$drive = Split-Path $InstallPath -Qualifier
$driveInfo = Get-PSDrive ($drive.TrimEnd(':'))
$freeSpaceGB = [math]::Round($driveInfo.Free / 1GB, 2)
$totalSpaceGB = [math]::Round($driveInfo.Used / 1GB + $freeSpaceGB, 2)
$usedSpaceGB = [math]::Round($driveInfo.Used / 1GB, 2)

Write-Host "  Drive: $drive" -ForegroundColor Gray
Write-Host "    Total: $totalSpaceGB GB" -ForegroundColor Gray
Write-Host "    Used:  $usedSpaceGB GB" -ForegroundColor Gray
Write-Host "    Free:  $freeSpaceGB GB" -ForegroundColor Gray

# Calculate required space (2x database size + 500MB for binaries)
if (Test-Path $dbPath) {
    $dbSize = (Get-Item $dbPath).Length
    $requiredSpaceGB = [math]::Round(($dbSize * 2 + 500MB) / 1GB, 2)

    if ($freeSpaceGB -ge $requiredSpaceGB) {
        Write-Host "  ✓ Sufficient disk space (need $requiredSpaceGB GB)" -ForegroundColor Green
    } else {
        Write-Host "  ✗ Insufficient disk space!" -ForegroundColor Red
        Write-Host "    Required: $requiredSpaceGB GB" -ForegroundColor Red
        Write-Host "    Available: $freeSpaceGB GB" -ForegroundColor Red
        $validationPassed = $false
    }
} else {
    # Assume 1GB database size if not found
    $requiredSpaceGB = 2.5
    if ($freeSpaceGB -ge $requiredSpaceGB) {
        Write-Host "  ✓ Sufficient disk space (estimated)" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ Low disk space (less than $requiredSpaceGB GB)" -ForegroundColor Yellow
    }
}

# Check 7: Configuration files
Write-Host "[7/7] Checking configuration..." -ForegroundColor Cyan
$configFiles = @("appsettings.json", "appsettings.Production.json", "web.config")
$configFound = $true

foreach ($configFile in $configFiles) {
    $configPath = Join-Path $InstallPath $configFile
    if (Test-Path $configPath) {
        Write-Host "  ✓ Found: $configFile" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ Missing: $configFile" -ForegroundColor Yellow
        $configFound = $false
    }
}

if ($configFound) {
    Write-Host "  All configuration files present" -ForegroundColor Gray
}

# Final result
Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
if ($validationPassed) {
    Write-Host "  ✓ VALIDATION PASSED" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "System is ready for update" -ForegroundColor Green
    exit 0
} else {
    Write-Host "  ✗ VALIDATION FAILED" -ForegroundColor Red
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Please resolve the issues above before proceeding with update" -ForegroundColor Red
    exit 1
}
