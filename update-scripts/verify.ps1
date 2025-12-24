<#
.SYNOPSIS
    Post-update verification for BedrockAG

.DESCRIPTION
    Performs comprehensive health checks after update to verify successful deployment.
    Tests app pool status, endpoint availability, database integrity, and event logs.

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER AppPoolName
    IIS Application Pool name (default: BedrockAG)

.PARAMETER BaseUrl
    Application base URL for endpoint testing (default: http://localhost)

.EXAMPLE
    .\verify.ps1
    .\verify.ps1 -BaseUrl "http://localhost:8080"

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible
#>

param(
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [string]$AppPoolName = "BedrockAG",
    [string]$BaseUrl = "http://localhost"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "   BedrockAG Post-Update Verification" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$verificationPassed = $true
$warnings = @()

# Check 1: App Pool Status
Write-Host "[1/6] Checking IIS Application Pool..." -ForegroundColor Cyan
try {
    Import-Module WebAdministration -ErrorAction Stop
    $appPoolState = (Get-WebAppPoolState -Name $AppPoolName).Value

    if ($appPoolState -eq "Started") {
        Write-Host "  ✓ App pool is running" -ForegroundColor Green
    } else {
        Write-Host "  ✗ App pool is not running: $appPoolState" -ForegroundColor Red
        $verificationPassed = $false
    }

    # Check app pool identity
    $appPool = Get-Item "IIS:\AppPools\$AppPoolName"
    $identity = $appPool.processModel.identityType
    Write-Host "    Identity: $identity" -ForegroundColor Gray

} catch {
    Write-Host "  ✗ Failed to check app pool: $($_.Exception.Message)" -ForegroundColor Red
    $verificationPassed = $false
}

# Check 2: Database Accessibility
Write-Host "[2/6] Checking database..." -ForegroundColor Cyan
$dbPath = Join-Path $InstallPath "compliance_tracker.db"

if (Test-Path $dbPath) {
    $db = Get-Item $dbPath
    $dbSizeMB = [math]::Round($db.Length / 1MB, 2)
    Write-Host "  ✓ Database exists: compliance_tracker.db ($dbSizeMB MB)" -ForegroundColor Green

    # Check last modified (should be recent if migrations ran)
    $lastModified = $db.LastWriteTime
    $minutesAgo = [math]::Round(((Get-Date) - $lastModified).TotalMinutes, 0)

    if ($minutesAgo -le 5) {
        Write-Host "    Last modified: $minutesAgo minutes ago (migrations likely ran)" -ForegroundColor Green
    } else {
        Write-Host "    Last modified: $lastModified" -ForegroundColor Gray
        $warnings += "Database was not recently modified - migrations may not have run"
    }
} else {
    Write-Host "  ✗ Database not found!" -ForegroundColor Red
    $verificationPassed = $false
}

# Check 3: Critical Files
Write-Host "[3/6] Checking application files..." -ForegroundColor Cyan
$criticalFiles = @(
    "BedrockAG.dll",
    "BedrockAG.exe",
    "web.config",
    "appsettings.json",
    "appsettings.Production.json"
)

$missingFiles = @()
foreach ($file in $criticalFiles) {
    $filePath = Join-Path $InstallPath $file
    if (Test-Path $filePath) {
        Write-Host "  ✓ $file" -ForegroundColor Green
    } else {
        Write-Host "  ✗ Missing: $file" -ForegroundColor Red
        $missingFiles += $file
        $verificationPassed = $false
    }
}

# Check assembly version
$dllPath = Join-Path $InstallPath "BedrockAG.dll"
if (Test-Path $dllPath) {
    try {
        $versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($dllPath)
        Write-Host "    Version: $($versionInfo.ProductVersion)" -ForegroundColor Cyan
    } catch {
        Write-Host "    Could not read version" -ForegroundColor Gray
    }
}

# Check 4: Endpoint Availability
Write-Host "[4/6] Testing application endpoints..." -ForegroundColor Cyan
$endpoints = @(
    @{ Url = "$BaseUrl/"; Name = "Home Page" },
    @{ Url = "$BaseUrl/Account/Login"; Name = "Login Page" },
    @{ Url = "$BaseUrl/Home/Privacy"; Name = "Privacy Page" }
)

$endpointFailures = 0
foreach ($endpoint in $endpoints) {
    try {
        Write-Host "  Testing: $($endpoint.Name)..." -ForegroundColor Gray

        $response = Invoke-WebRequest -Uri $endpoint.Url -UseBasicParsing -TimeoutSec 10 -ErrorAction Stop

        if ($response.StatusCode -eq 200) {
            Write-Host "    ✓ $($endpoint.Name) - Status: $($response.StatusCode)" -ForegroundColor Green
        } else {
            Write-Host "    ⚠ $($endpoint.Name) - Status: $($response.StatusCode)" -ForegroundColor Yellow
            $warnings += "$($endpoint.Name) returned status $($response.StatusCode)"
        }
    } catch {
        Write-Host "    ✗ $($endpoint.Name) - FAILED: $($_.Exception.Message)" -ForegroundColor Red
        $endpointFailures++

        # Don't fail verification on endpoint errors - app might need more time to start
        $warnings += "$($endpoint.Name) is not responding"
    }
}

if ($endpointFailures -eq $endpoints.Count) {
    Write-Host "  ⚠ All endpoints failed - application may still be starting" -ForegroundColor Yellow
    $warnings += "All HTTP endpoints are unavailable"
} elseif ($endpointFailures -gt 0) {
    Write-Host "  ⚠ Some endpoints failed" -ForegroundColor Yellow
}

# Check 5: Event Log Errors
Write-Host "[5/6] Checking Windows Event Log..." -ForegroundColor Cyan
try {
    # Check for errors in the last 10 minutes
    $since = (Get-Date).AddMinutes(-10)
    $errors = Get-EventLog -LogName Application -After $since -EntryType Error -Source "IIS*","ASP*",".NET*" -ErrorAction SilentlyContinue | Select-Object -First 10

    if ($errors) {
        Write-Host "  ⚠ Found $($errors.Count) error(s) in Event Log (last 10 minutes)" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "  Recent Errors:" -ForegroundColor Yellow

        foreach ($error in $errors) {
            Write-Host "    [$($error.TimeGenerated)] $($error.Source): $($error.Message.Substring(0, [Math]::Min(100, $error.Message.Length)))..." -ForegroundColor Gray
        }

        $warnings += "$($errors.Count) errors found in Event Log"
    } else {
        Write-Host "  ✓ No errors in Event Log (last 10 minutes)" -ForegroundColor Green
    }
} catch {
    Write-Host "  ⚠ Could not check Event Log: $($_.Exception.Message)" -ForegroundColor Yellow
}

# Check 6: Disk Space
Write-Host "[6/6] Checking disk space..." -ForegroundColor Cyan
$drive = Split-Path $InstallPath -Qualifier
$driveInfo = Get-PSDrive ($drive.TrimEnd(':'))
$freeSpaceGB = [math]::Round($driveInfo.Free / 1GB, 2)

Write-Host "  Free space on $drive`: $freeSpaceGB GB" -ForegroundColor Gray

if ($freeSpaceGB -lt 1) {
    Write-Host "  ⚠ Low disk space (less than 1 GB free)" -ForegroundColor Yellow
    $warnings += "Low disk space: $freeSpaceGB GB free"
} else {
    Write-Host "  ✓ Sufficient disk space" -ForegroundColor Green
}

# Final Result
Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan

if ($verificationPassed -and $warnings.Count -eq 0) {
    Write-Host "  ✓ VERIFICATION PASSED" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "All checks passed - application is healthy" -ForegroundColor Green
    exit 0

} elseif ($verificationPassed -and $warnings.Count -gt 0) {
    Write-Host "  ⚠ VERIFICATION PASSED WITH WARNINGS" -ForegroundColor Yellow
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Critical checks passed, but some warnings detected:" -ForegroundColor Yellow
    foreach ($warning in $warnings) {
        Write-Host "  - $warning" -ForegroundColor Yellow
    }
    Write-Host ""
    Write-Host "Application is likely functional, but review warnings above" -ForegroundColor Yellow
    exit 0

} else {
    Write-Host "  ✗ VERIFICATION FAILED" -ForegroundColor Red
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Critical issues detected:" -ForegroundColor Red

    if ($missingFiles.Count -gt 0) {
        Write-Host "  Missing files: $($missingFiles -join ', ')" -ForegroundColor Red
    }

    if ($warnings.Count -gt 0) {
        Write-Host ""
        Write-Host "Additional warnings:" -ForegroundColor Yellow
        foreach ($warning in $warnings) {
            Write-Host "  - $warning" -ForegroundColor Yellow
        }
    }

    Write-Host ""
    Write-Host "Consider rolling back to previous version" -ForegroundColor Red
    exit 1
}
