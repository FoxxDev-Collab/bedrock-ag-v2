<#
.SYNOPSIS
    Rollback BedrockAG to previous version from backup

.DESCRIPTION
    Restores database, configuration, and binaries from a backup created by backup.ps1.
    Use this when an update fails or causes issues.

    CRITICAL: This will overwrite current database and configuration!
    Only run this if you are certain you need to rollback.

.PARAMETER BackupPath
    Path to backup folder created by backup.ps1 (REQUIRED)

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER AppPoolName
    IIS Application Pool name (default: BedrockAG)

.PARAMETER SkipVerification
    Skip post-rollback verification (not recommended)

.EXAMPLE
    .\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_20250107_143052"

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible

    WARNING: This is a destructive operation!
    - Current database will be replaced with backup
    - Current configuration will be replaced with backup
    - Current binaries will be replaced with backup

    Always verify backup contents before rollback!
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$BackupPath,
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [string]$AppPoolName = "BedrockAG",
    [switch]$SkipVerification
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
Write-Host "   BedrockAG ROLLBACK" -ForegroundColor Red
Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
Write-Host ""
Write-Host "⚠ WARNING: This will restore from backup!" -ForegroundColor Yellow
Write-Host "⚠ Current database and files will be REPLACED!" -ForegroundColor Yellow
Write-Host ""

# Validate backup exists
if (-not (Test-Path $BackupPath)) {
    throw "Backup path not found: $BackupPath"
}

Write-Host "Backup location: $BackupPath" -ForegroundColor Cyan
Write-Host ""

# Read backup manifest
$manifestPath = Join-Path $BackupPath "manifest.json"
if (Test-Path $manifestPath) {
    try {
        $manifest = Get-Content $manifestPath | ConvertFrom-Json
        Write-Host "Backup Information:" -ForegroundColor Cyan
        Write-Host "  Backup Date: $($manifest.BackupDate)" -ForegroundColor Gray
        Write-Host "  Version: $($manifest.CurrentVersion)" -ForegroundColor Gray
        Write-Host "  Database Size: $($manifest.DatabaseSizeMB) MB" -ForegroundColor Gray
        Write-Host "  Created By: $($manifest.BackupCreatedBy)" -ForegroundColor Gray
        Write-Host ""
    } catch {
        Write-Host "⚠ Could not read backup manifest" -ForegroundColor Yellow
    }
} else {
    Write-Host "⚠ Backup manifest not found - backup may be incomplete" -ForegroundColor Yellow
    Write-Host ""
}

# Confirm rollback
Write-Host "Do you want to proceed with rollback? (Type 'YES' to confirm)" -ForegroundColor Yellow
$confirmation = Read-Host

if ($confirmation -ne "YES") {
    Write-Host ""
    Write-Host "Rollback cancelled" -ForegroundColor Gray
    exit 0
}

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "   INITIATING ROLLBACK" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

try {
    # Step 1: Stop IIS Application Pool
    Write-Host "[1/5] Stopping IIS Application Pool..." -ForegroundColor Cyan
    try {
        Import-Module WebAdministration -ErrorAction Stop
        $appPoolState = (Get-WebAppPoolState -Name $AppPoolName).Value

        if ($appPoolState -eq "Started") {
            Stop-WebAppPool -Name $AppPoolName
            Write-Host "  ✓ App pool stopped" -ForegroundColor Green
        } else {
            Write-Host "  App pool was already stopped" -ForegroundColor Gray
        }

        # Wait for process to fully stop
        Start-Sleep -Seconds 5

        # Ensure w3wp process is gone
        $maxWait = 30
        $waited = 0
        while ((Get-Process -Name "w3wp" -ErrorAction SilentlyContinue) -and $waited -lt $maxWait) {
            Start-Sleep -Seconds 1
            $waited++
        }

        if ($waited -ge $maxWait) {
            Write-Host "  ⚠ w3wp process may still be running" -ForegroundColor Yellow
        }

    } catch {
        Write-Host "  ⚠ Could not stop app pool: $($_.Exception.Message)" -ForegroundColor Yellow
        Write-Host "    Continuing with rollback..." -ForegroundColor Gray
    }

    # Step 2: Restore Database
    Write-Host "[2/5] Restoring database..." -ForegroundColor Cyan
    $backupDbPath = Join-Path $BackupPath "compliance_tracker.db"
    $installDbPath = Join-Path $InstallPath "compliance_tracker.db"

    if (Test-Path $backupDbPath) {
        # Remove current database and WAL files
        if (Test-Path $installDbPath) {
            Remove-Item $installDbPath -Force
            Remove-Item "$installDbPath-wal" -Force -ErrorAction SilentlyContinue
            Remove-Item "$installDbPath-shm" -Force -ErrorAction SilentlyContinue
        }

        # Copy backup database
        Copy-Item $backupDbPath $installDbPath -Force
        Write-Host "  ✓ Database restored: compliance_tracker.db" -ForegroundColor Green

        # Copy WAL files if they exist in backup
        if (Test-Path (Join-Path $BackupPath "compliance_tracker.db-wal")) {
            Copy-Item (Join-Path $BackupPath "compliance_tracker.db-wal") "$installDbPath-wal" -Force -ErrorAction SilentlyContinue
            Write-Host "  ✓ WAL file restored" -ForegroundColor Green
        }

        if (Test-Path (Join-Path $BackupPath "compliance_tracker.db-shm")) {
            Copy-Item (Join-Path $BackupPath "compliance_tracker.db-shm") "$installDbPath-shm" -Force -ErrorAction SilentlyContinue
            Write-Host "  ✓ SHM file restored" -ForegroundColor Green
        }

        $restoredSize = [math]::Round((Get-Item $installDbPath).Length / 1MB, 2)
        Write-Host "    Restored size: $restoredSize MB" -ForegroundColor Gray

    } else {
        Write-Host "  ⚠ Database not found in backup!" -ForegroundColor Yellow
    }

    # Step 3: Restore Configuration
    Write-Host "[3/5] Restoring configuration..." -ForegroundColor Cyan
    $configBackupPath = Join-Path $BackupPath "config"

    if (Test-Path $configBackupPath) {
        $configFiles = Get-ChildItem $configBackupPath -File
        foreach ($file in $configFiles) {
            Copy-Item $file.FullName (Join-Path $InstallPath $file.Name) -Force
            Write-Host "  ✓ Restored: $($file.Name)" -ForegroundColor Green
        }
    } else {
        Write-Host "  ⚠ Configuration backup not found!" -ForegroundColor Yellow
    }

    # Step 4: Restore Binaries
    Write-Host "[4/5] Restoring application binaries..." -ForegroundColor Cyan
    $binBackupPath = Join-Path $BackupPath "binaries"

    if (Test-Path $binBackupPath) {
        $binaryFiles = Get-ChildItem $binBackupPath -File
        $restoredCount = 0

        foreach ($file in $binaryFiles) {
            Copy-Item $file.FullName (Join-Path $InstallPath $file.Name) -Force
            $restoredCount++
        }

        Write-Host "  ✓ Restored $restoredCount binary files" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ Binaries backup not found!" -ForegroundColor Yellow
    }

    # Step 5: Start Application
    Write-Host "[5/5] Starting application..." -ForegroundColor Cyan
    try {
        Start-WebAppPool -Name $AppPoolName
        Write-Host "  ✓ App pool started" -ForegroundColor Green
        Start-Sleep -Seconds 5
    } catch {
        Write-Host "  ⚠ Could not start app pool: $($_.Exception.Message)" -ForegroundColor Yellow
        Write-Host "    You may need to start it manually" -ForegroundColor Gray
    }

    Write-Host ""
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host "  ✓ ROLLBACK COMPLETED" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host ""

    # Run verification unless skipped
    if (-not $SkipVerification) {
        Write-Host "Running post-rollback verification..." -ForegroundColor Cyan
        Write-Host ""

        $verifyScript = Join-Path $PSScriptRoot "verify.ps1"
        if (Test-Path $verifyScript) {
            try {
                & $verifyScript -InstallPath $InstallPath -AppPoolName $AppPoolName
            } catch {
                Write-Host "  ⚠ Verification encountered errors" -ForegroundColor Yellow
            }
        } else {
            Write-Host "  ⚠ Verification script not found: $verifyScript" -ForegroundColor Yellow
            Write-Host "    Manually verify application is working" -ForegroundColor Yellow
        }
    }

    Write-Host ""
    Write-Host "Rollback Summary:" -ForegroundColor Cyan
    Write-Host "  Restored from: $BackupPath" -ForegroundColor White
    Write-Host "  Installation: $InstallPath" -ForegroundColor White
    Write-Host ""
    Write-Host "✓ Application restored to backup version" -ForegroundColor Green
    Write-Host "  Test application at: http://localhost" -ForegroundColor Gray
    Write-Host ""

} catch {
    Write-Host ""
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host "  ✗ ROLLBACK FAILED" -ForegroundColor Red
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Application may be in inconsistent state!" -ForegroundColor Red
    Write-Host "Action required:" -ForegroundColor Yellow
    Write-Host "  1. Check IIS Application Pool status" -ForegroundColor Gray
    Write-Host "  2. Verify database file exists and is accessible" -ForegroundColor Gray
    Write-Host "  3. Review backup contents at: $BackupPath" -ForegroundColor Gray
    Write-Host "  4. Consider manual restore from backup" -ForegroundColor Gray
    Write-Host ""

    # Try to restart app pool
    try {
        Start-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue
    } catch {
        # Ignore errors
    }

    throw
}
