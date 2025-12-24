<#
.SYNOPSIS
    Comprehensive backup script for BedrockAG before updates

.DESCRIPTION
    Creates timestamped backup of database, configuration, and binaries.
    Backup includes manifest with metadata for tracking and verification.
    CRITICAL: Always run this before any update operation.

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER BackupRoot
    Root directory for backups (default: C:\BedrockAG_Backups)

.PARAMETER AppPoolName
    IIS Application Pool name (default: BedrockAG) - Used to get current version info

.PARAMETER StopAppPool
    Stop app pool before backup (recommended for clean backup)

.OUTPUTS
    Returns backup path on success

.EXAMPLE
    .\backup.ps1
    .\backup.ps1 -InstallPath "C:\inetpub\wwwroot\BedrockAG" -BackupRoot "D:\Backups"
    $backupPath = .\backup.ps1 -StopAppPool

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible

    IMPORTANT: Backup includes encrypted database. Encryption password MUST be preserved.
    Lost password = unrecoverable database!
#>

param(
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG",
    [string]$BackupRoot = "C:\BedrockAG_Backups",
    [string]$AppPoolName = "BedrockAG",
    [switch]$StopAppPool
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "   BedrockAG Backup" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Create backup root if it doesn't exist
if (-not (Test-Path $BackupRoot)) {
    Write-Host "Creating backup directory: $BackupRoot" -ForegroundColor Yellow
    New-Item -Path $BackupRoot -ItemType Directory -Force | Out-Null
}

# Generate timestamped backup folder
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backupPath = Join-Path $BackupRoot "backup_$timestamp"

Write-Host "Backup location: $backupPath" -ForegroundColor Cyan
Write-Host ""

try {
    # Create backup directory
    New-Item -Path $backupPath -ItemType Directory -Force | Out-Null

    # Optional: Stop app pool for clean backup
    if ($StopAppPool) {
        Write-Host "[1/5] Stopping IIS Application Pool..." -ForegroundColor Cyan
        try {
            Import-Module WebAdministration -ErrorAction Stop
            $appPoolState = (Get-WebAppPoolState -Name $AppPoolName).Value

            if ($appPoolState -eq "Started") {
                Stop-WebAppPool -Name $AppPoolName
                Write-Host "  ✓ App pool stopped" -ForegroundColor Green

                # Wait for process to fully stop
                Start-Sleep -Seconds 3
            } else {
                Write-Host "  App pool was already stopped" -ForegroundColor Gray
            }
        } catch {
            Write-Host "  ⚠ Could not stop app pool: $($_.Exception.Message)" -ForegroundColor Yellow
            Write-Host "    Continuing with backup anyway..." -ForegroundColor Gray
        }
    } else {
        Write-Host "[1/5] Skipping app pool stop (may result in locked files)" -ForegroundColor Yellow
    }

    # Backup database
    Write-Host "[2/5] Backing up database..." -ForegroundColor Cyan
    $dbPath = Join-Path $InstallPath "compliance_tracker.db"

    if (Test-Path $dbPath) {
        $dbSize = (Get-Item $dbPath).Length
        $dbSizeMB = [math]::Round($dbSize / 1MB, 2)

        Write-Host "  Database size: $dbSizeMB MB" -ForegroundColor Gray

        try {
            # Copy main database file
            Copy-Item $dbPath $backupPath -Force
            Write-Host "  ✓ Database backed up: compliance_tracker.db" -ForegroundColor Green

            # Copy SQLite WAL files if they exist
            $walFile = "$dbPath-wal"
            $shmFile = "$dbPath-shm"

            if (Test-Path $walFile) {
                Copy-Item $walFile $backupPath -Force -ErrorAction SilentlyContinue
                Write-Host "  ✓ WAL file backed up" -ForegroundColor Green
            }

            if (Test-Path $shmFile) {
                Copy-Item $shmFile $backupPath -Force -ErrorAction SilentlyContinue
                Write-Host "  ✓ SHM file backed up" -ForegroundColor Green
            }
        } catch {
            throw "Failed to backup database: $($_.Exception.Message)"
        }
    } else {
        Write-Host "  ⚠ Database not found at: $dbPath" -ForegroundColor Yellow
        Write-Host "    Continuing with configuration and binary backup..." -ForegroundColor Gray
    }

    # Backup configuration files
    Write-Host "[3/5] Backing up configuration..." -ForegroundColor Cyan
    $configFiles = @(
        "appsettings.json",
        "appsettings.Production.json",
        "appsettings.Development.json",
        "web.config"
    )

    $configBackupPath = Join-Path $backupPath "config"
    New-Item -Path $configBackupPath -ItemType Directory -Force | Out-Null

    foreach ($configFile in $configFiles) {
        $configPath = Join-Path $InstallPath $configFile
        if (Test-Path $configPath) {
            Copy-Item $configPath $configBackupPath -Force
            Write-Host "  ✓ Backed up: $configFile" -ForegroundColor Green
        }
    }

    # Backup application binaries (for rollback)
    Write-Host "[4/5] Backing up application binaries..." -ForegroundColor Cyan
    $binBackup = Join-Path $backupPath "binaries"
    New-Item -Path $binBackup -ItemType Directory -Force | Out-Null

    # Copy critical executable files
    $binaryPatterns = @("*.dll", "*.exe", "*.deps.json", "*.runtimeconfig.json")
    $binaryCount = 0

    foreach ($pattern in $binaryPatterns) {
        $files = Get-ChildItem -Path $InstallPath -Filter $pattern -File -ErrorAction SilentlyContinue
        foreach ($file in $files) {
            Copy-Item $file.FullName $binBackup -Force
            $binaryCount++
        }
    }

    Write-Host "  ✓ Backed up $binaryCount binary files" -ForegroundColor Green

    # Create backup manifest
    Write-Host "[5/5] Creating backup manifest..." -ForegroundColor Cyan

    # Try to get current version from database (if accessible)
    $currentVersion = "Unknown"
    try {
        # This would require SQLite CLI or .NET code to query
        # For now, we'll try to get it from the DLL
        $dllPath = Join-Path $InstallPath "BedrockAG.dll"
        if (Test-Path $dllPath) {
            $versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($dllPath)
            $currentVersion = $versionInfo.ProductVersion
        }
    } catch {
        # Version detection failed, continue with Unknown
    }

    $manifest = @{
        BackupDate = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        BackupDateUTC = (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss")
        Timestamp = $timestamp
        InstallPath = $InstallPath
        AppPoolName = $AppPoolName
        CurrentVersion = $currentVersion
        DatabasePath = $dbPath
        DatabaseExists = (Test-Path $dbPath)
        DatabaseSize = if (Test-Path $dbPath) { (Get-Item $dbPath).Length } else { 0 }
        DatabaseSizeMB = if (Test-Path $dbPath) { [math]::Round((Get-Item $dbPath).Length / 1MB, 2) } else { 0 }
        ConfigFilesBackedUp = $configFiles.Count
        BinaryFilesBackedUp = $binaryCount
        BackupCreatedBy = [Environment]::UserName
        ComputerName = $env:COMPUTERNAME
        BackupScriptVersion = "1.0.0"
    }

    # Save manifest as JSON
    $manifestPath = Join-Path $backupPath "manifest.json"
    $manifest | ConvertTo-Json -Depth 5 | Out-File $manifestPath -Encoding UTF8

    # Also save as human-readable text
    $readmePath = Join-Path $backupPath "README.txt"
    $readmeContent = @"
BedrockAG Backup
================

Backup Date: $($manifest.BackupDate)
Backup Location: $backupPath
Installation Path: $($manifest.InstallPath)
Current Version: $($manifest.CurrentVersion)

Database:
  - File: compliance_tracker.db
  - Size: $($manifest.DatabaseSizeMB) MB
  - Exists: $($manifest.DatabaseExists)

IMPORTANT NOTES:
  - Database is ENCRYPTED with SQLCipher
  - Encryption password MUST be preserved to restore
  - Password is stored in appsettings.Production.json
  - Lost password = UNRECOVERABLE DATABASE

Configuration Files: $($manifest.ConfigFilesBackedUp) files
Binary Files: $($manifest.BinaryFilesBackedUp) files

Created By: $($manifest.BackupCreatedBy)
Computer: $($manifest.ComputerName)

To restore this backup, run:
  .\rollback.ps1 -BackupPath "$backupPath"

"@

    $readmeContent | Out-File $readmePath -Encoding UTF8

    Write-Host "  ✓ Manifest created" -ForegroundColor Green

    # Restart app pool if we stopped it
    if ($StopAppPool) {
        Write-Host ""
        Write-Host "Restarting IIS Application Pool..." -ForegroundColor Cyan
        try {
            Start-WebAppPool -Name $AppPoolName
            Write-Host "  ✓ App pool restarted" -ForegroundColor Green
        } catch {
            Write-Host "  ⚠ Could not restart app pool: $($_.Exception.Message)" -ForegroundColor Yellow
            Write-Host "    You may need to start it manually" -ForegroundColor Gray
        }
    }

    Write-Host ""
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host "  ✓ BACKUP COMPLETED SUCCESSFULLY" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host ""
    Write-Host "Backup Details:" -ForegroundColor Cyan
    Write-Host "  Location: $backupPath" -ForegroundColor White
    Write-Host "  Database: $($manifest.DatabaseSizeMB) MB" -ForegroundColor White
    Write-Host "  Config Files: $($manifest.ConfigFilesBackedUp)" -ForegroundColor White
    Write-Host "  Binary Files: $($manifest.BinaryFilesBackedUp)" -ForegroundColor White
    Write-Host ""
    Write-Host "To restore, run: .\rollback.ps1 -BackupPath `"$backupPath`"" -ForegroundColor Gray
    Write-Host ""

    # Return backup path for use in calling script
    return $backupPath

} catch {
    Write-Host ""
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host "  ✗ BACKUP FAILED" -ForegroundColor Red
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""

    # Try to restart app pool if we stopped it
    if ($StopAppPool) {
        try {
            Start-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue
        } catch {
            # Ignore errors on restart attempt
        }
    }

    throw
}
