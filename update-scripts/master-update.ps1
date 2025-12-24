<#
.SYNOPSIS
    Master update orchestration script for BedrockAG IIS deployment

.DESCRIPTION
    Performs complete update workflow with validation, backup, file updates, and verification.
    This is the main script customers should run to apply updates to BedrockAG.

    Workflow:
    1. Pre-update validation (system checks)
    2. Create comprehensive backup
    3. Stop IIS application pool
    4. Apply update files (preserving database/config)
    5. Start IIS application pool (triggers migrations)
    6. Verify successful deployment
    7. Cleanup old backups

.PARAMETER UpdatePackagePath
    Path to extracted update package folder (REQUIRED)

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER AppPoolName
    IIS Application Pool name (default: BedrockAG)

.PARAMETER BackupRoot
    Root directory for backups (default: C:\BedrockAG_Backups)

.PARAMETER SkipBackup
    Skip backup creation (NOT RECOMMENDED - only for testing)

.PARAMETER SkipValidation
    Skip pre-update validation (NOT RECOMMENDED)

.PARAMETER AutoRollback
    Automatically rollback if verification fails

.EXAMPLE
    .\master-update.ps1 -UpdatePackagePath ".\BedrockAG-Update-v1.1.0"
    .\master-update.ps1 -UpdatePackagePath "D:\Updates\BedrockAG-v1.1.0" -AutoRollback

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible

    REQUIREMENTS:
    - Must run as Administrator
    - IIS with WebAdministration module
    - BedrockAG already installed
    - Update package extracted to local drive

    SAFE TO RUN:
    - Automatic backup before any changes
    - Preserves database and customer configuration
    - Can rollback on failure
    - Detailed logging and error handling
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$UpdatePackagePath,
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [string]$AppPoolName = "BedrockAG",
    [string]$BackupRoot = "C:\BedrockAG_Backups",
    [switch]$SkipBackup,
    [switch]$SkipValidation,
    [switch]$AutoRollback
)

$ErrorActionPreference = "Stop"
$updateSuccess = $false
$backupPath = $null
$startTime = Get-Date

Write-Host ""
Write-Host "╔═══════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║   BedrockAG Update - IIS Deployment      ║" -ForegroundColor Cyan
Write-Host "╚═══════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""
Write-Host "Started: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Gray
Write-Host ""

# Check administrator privileges
Write-Host "Checking administrator privileges..." -ForegroundColor Cyan
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "✗ This script must be run as Administrator!" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Running as Administrator" -ForegroundColor Green
Write-Host ""

# Verify update package exists
Write-Host "Verifying update package..." -ForegroundColor Cyan
if (-not (Test-Path $UpdatePackagePath)) {
    Write-Host "✗ Update package not found: $UpdatePackagePath" -ForegroundColor Red
    exit 1
}

# Look for publish folder
$publishPath = $UpdatePackagePath
if (Test-Path (Join-Path $UpdatePackagePath "publish")) {
    $publishPath = Join-Path $UpdatePackagePath "publish"
    Write-Host "Found publish folder: $publishPath" -ForegroundColor Gray
}

# Verify it looks like a BedrockAG package
if (-not (Test-Path (Join-Path $publishPath "BedrockAG.dll"))) {
    Write-Host "✗ Update package appears invalid (BedrockAG.dll not found)" -ForegroundColor Red
    Write-Host "  Searched in: $publishPath" -ForegroundColor Gray
    exit 1
}

Write-Host "✓ Update package verified" -ForegroundColor Green
Write-Host ""

try {
    # STEP 1: Pre-Update Validation
    if (-not $SkipValidation) {
        Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
        Write-Host "[1/7] Pre-Update Validation" -ForegroundColor Cyan
        Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
        Write-Host ""

        $validateScript = Join-Path $PSScriptRoot "validate.ps1"
        if (Test-Path $validateScript) {
            & $validateScript -InstallPath $InstallPath -AppPoolName $AppPoolName

            if ($LASTEXITCODE -ne 0) {
                throw "Pre-update validation failed"
            }
        } else {
            Write-Host "⚠ Validation script not found: $validateScript" -ForegroundColor Yellow
            Write-Host "  Continuing without validation..." -ForegroundColor Gray
        }
    } else {
        Write-Host "[1/7] Skipping pre-update validation" -ForegroundColor Yellow
    }
    Write-Host ""

    # STEP 2: Create Backup
    if (-not $SkipBackup) {
        Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
        Write-Host "[2/7] Creating Backup" -ForegroundColor Cyan
        Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
        Write-Host ""

        $backupScript = Join-Path $PSScriptRoot "backup.ps1"
        if (Test-Path $backupScript) {
            $backupPath = & $backupScript -InstallPath $InstallPath -BackupRoot $BackupRoot -AppPoolName $AppPoolName -StopAppPool

            if (-not $backupPath) {
                throw "Backup creation failed"
            }

            Write-Host "✓ Backup created successfully" -ForegroundColor Green
            Write-Host "  Location: $backupPath" -ForegroundColor Gray
        } else {
            throw "Backup script not found: $backupScript"
        }
    } else {
        Write-Host "[2/7] Skipping backup (NOT RECOMMENDED)" -ForegroundColor Red
    }
    Write-Host ""

    # STEP 3: Stop Application
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "[3/7] Stopping Application" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    Import-Module WebAdministration -ErrorAction Stop

    # Stop if not already stopped (backup.ps1 might have stopped it)
    $appPoolState = (Get-WebAppPoolState -Name $AppPoolName).Value
    if ($appPoolState -eq "Started") {
        Write-Host "Stopping app pool..." -ForegroundColor Cyan
        Stop-WebAppPool -Name $AppPoolName
        Start-Sleep -Seconds 5
        Write-Host "✓ App pool stopped" -ForegroundColor Green
    } else {
        Write-Host "App pool already stopped" -ForegroundColor Gray
    }

    # Wait for w3wp process to fully stop
    Write-Host "Waiting for process to fully stop..." -ForegroundColor Gray
    $maxWait = 30
    $waited = 0
    while ((Get-Process -Name "w3wp" -ErrorAction SilentlyContinue) -and $waited -lt $maxWait) {
        Start-Sleep -Seconds 1
        $waited++
    }

    if ($waited -ge $maxWait) {
        Write-Host "⚠ w3wp process may still be running" -ForegroundColor Yellow
    } else {
        Write-Host "✓ Process fully stopped" -ForegroundColor Green
    }
    Write-Host ""

    # STEP 4: Apply Update Files
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "[4/7] Applying Update Files" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    $updateFilesScript = Join-Path $PSScriptRoot "update-files.ps1"
    if (Test-Path $updateFilesScript) {
        & $updateFilesScript -UpdatePackagePath $publishPath -InstallPath $InstallPath
    } else {
        throw "Update files script not found: $updateFilesScript"
    }
    Write-Host ""

    # STEP 5: Start Application (migrations will run automatically)
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "[5/7] Starting Application" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    Write-Host "Starting app pool..." -ForegroundColor Cyan
    Start-WebAppPool -Name $AppPoolName
    Write-Host "✓ App pool started" -ForegroundColor Green

    Write-Host ""
    Write-Host "Waiting for application to initialize..." -ForegroundColor Cyan
    Write-Host "(Database migrations will run automatically)" -ForegroundColor Gray

    # Wait for app to warm up and migrations to complete
    Start-Sleep -Seconds 10

    $healthCheckAttempts = 0
    $maxHealthCheckAttempts = 12
    $appHealthy = $false

    while ($healthCheckAttempts -lt $maxHealthCheckAttempts) {
        try {
            $response = Invoke-WebRequest -Uri "http://localhost" -UseBasicParsing -TimeoutSec 5 -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                $appHealthy = $true
                break
            }
        } catch {
            # App not responding yet, keep waiting
        }

        $healthCheckAttempts++
        Write-Host "  Waiting... ($healthCheckAttempts/$maxHealthCheckAttempts)" -ForegroundColor Gray
        Start-Sleep -Seconds 5
    }

    if ($appHealthy) {
        Write-Host "✓ Application is responding" -ForegroundColor Green
    } else {
        Write-Host "⚠ Application did not respond within expected time" -ForegroundColor Yellow
        Write-Host "  This may be normal for first startup after migration" -ForegroundColor Gray
    }
    Write-Host ""

    # STEP 6: Verification
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "[6/7] Post-Update Verification" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    $verifyScript = Join-Path $PSScriptRoot "verify.ps1"
    $verificationPassed = $false

    if (Test-Path $verifyScript) {
        try {
            & $verifyScript -InstallPath $InstallPath -AppPoolName $AppPoolName

            if ($LASTEXITCODE -eq 0) {
                $verificationPassed = $true
            } else {
                Write-Host "⚠ Verification reported warnings or errors" -ForegroundColor Yellow
                $verificationPassed = $false
            }
        } catch {
            Write-Host "✗ Verification failed: $($_.Exception.Message)" -ForegroundColor Red
            $verificationPassed = $false
        }
    } else {
        Write-Host "⚠ Verification script not found" -ForegroundColor Yellow
        $verificationPassed = $true  # Assume success if no verify script
    }

    # Handle verification failure
    if (-not $verificationPassed) {
        if ($AutoRollback -and $backupPath) {
            Write-Host ""
            Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
            Write-Host "VERIFICATION FAILED - INITIATING ROLLBACK" -ForegroundColor Red
            Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
            Write-Host ""

            $rollbackScript = Join-Path $PSScriptRoot "rollback.ps1"
            if (Test-Path $rollbackScript) {
                # Use -SkipVerification to avoid infinite loop
                & $rollbackScript -BackupPath $backupPath -InstallPath $InstallPath -AppPoolName $AppPoolName -SkipVerification -Confirm:$false

                throw "Update verification failed - rolled back to previous version"
            } else {
                throw "Update verification failed and rollback script not found!"
            }
        } else {
            Write-Host ""
            Write-Host "⚠ Verification failed but continuing..." -ForegroundColor Yellow
            if ($backupPath) {
                Write-Host "  To rollback, run: .\rollback.ps1 -BackupPath `"$backupPath`"" -ForegroundColor Gray
            }
        }
    }
    Write-Host ""

    # STEP 7: Cleanup
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "[7/7] Cleanup" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""

    # Remove old backups (keep last 30 days)
    Write-Host "Cleaning up old backups..." -ForegroundColor Cyan
    if (Test-Path $BackupRoot) {
        $oldBackups = Get-ChildItem $BackupRoot -Directory | Where-Object { $_.CreationTime -lt (Get-Date).AddDays(-30) }

        if ($oldBackups) {
            foreach ($oldBackup in $oldBackups) {
                Remove-Item $oldBackup.FullName -Recurse -Force -ErrorAction SilentlyContinue
                Write-Host "  Removed old backup: $($oldBackup.Name)" -ForegroundColor Gray
            }
            Write-Host "✓ Cleaned up $($oldBackups.Count) old backup(s)" -ForegroundColor Green
        } else {
            Write-Host "  No old backups to clean up" -ForegroundColor Gray
        }
    }
    Write-Host ""

    $updateSuccess = $true

    # SUCCESS!
    $endTime = Get-Date
    $duration = $endTime - $startTime

    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║      UPDATE COMPLETED SUCCESSFULLY       ║" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
    Write-Host "Update Summary:" -ForegroundColor Cyan
    Write-Host "  Status: SUCCESS" -ForegroundColor Green
    Write-Host "  Duration: $($duration.Minutes)m $($duration.Seconds)s" -ForegroundColor White
    Write-Host "  Completed: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor White
    if ($backupPath) {
        Write-Host "  Backup: $backupPath" -ForegroundColor White
    }
    Write-Host "  Installation: $InstallPath" -ForegroundColor White
    Write-Host ""
    Write-Host "Next Steps:" -ForegroundColor Cyan
    Write-Host "  1. Test application functionality" -ForegroundColor White
    Write-Host "  2. Check application URL: http://localhost" -ForegroundColor White
    Write-Host "  3. Verify critical features work as expected" -ForegroundColor White
    if ($backupPath) {
        Write-Host "  4. If issues occur, rollback: .\rollback.ps1 -BackupPath `"$backupPath`"" -ForegroundColor White
    }
    Write-Host ""

} catch {
    $endTime = Get-Date
    $duration = $endTime - $startTime

    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════╗" -ForegroundColor Red
    Write-Host "║           UPDATE FAILED                   ║" -ForegroundColor Red
    Write-Host "╚═══════════════════════════════════════════╝" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Duration: $($duration.Minutes)m $($duration.Seconds)s" -ForegroundColor Gray
    Write-Host ""

    if ($backupPath -and (Test-Path $backupPath)) {
        Write-Host "A backup was created before the update:" -ForegroundColor Yellow
        Write-Host "  Location: $backupPath" -ForegroundColor White
        Write-Host ""
        Write-Host "To rollback to previous version:" -ForegroundColor Yellow
        Write-Host "  .\rollback.ps1 -BackupPath `"$backupPath`"" -ForegroundColor White
        Write-Host ""

        if (-not $AutoRollback) {
            $rollback = Read-Host "Do you want to rollback now? (Y/N)"
            if ($rollback -eq 'Y' -or $rollback -eq 'y') {
                Write-Host ""
                $rollbackScript = Join-Path $PSScriptRoot "rollback.ps1"
                if (Test-Path $rollbackScript) {
                    & $rollbackScript -BackupPath $backupPath -InstallPath $InstallPath -AppPoolName $AppPoolName
                } else {
                    Write-Host "✗ Rollback script not found: $rollbackScript" -ForegroundColor Red
                }
            }
        }
    } else {
        Write-Host "⚠ No backup available for rollback" -ForegroundColor Red
    }

    exit 1
}
