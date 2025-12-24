<#
.SYNOPSIS
    Apply update files to BedrockAG installation

.DESCRIPTION
    Copies new application binaries while preserving database and customer configuration.
    Uses robocopy for efficient file synchronization with exclusion patterns.

.PARAMETER InstallPath
    Path to BedrockAG installation (default: C:\inetpub\wwwroot\BedrockAG)

.PARAMETER UpdatePackagePath
    Path to extracted update package publish folder

.EXAMPLE
    .\update-files.ps1 -UpdatePackagePath ".\BedrockAG-Update-v1.1.0\publish"

.NOTES
    Author: Foxx Cyber LLC
    Version: 1.0.0
    Air-gapped deployment compatible

    IMPORTANT: This script should only be run when IIS app pool is STOPPED
    to avoid file locking issues.
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$UpdatePackagePath,
    [string]$InstallPath = "C:\inetpub\wwwroot\BedrockAG"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "   BedrockAG File Update" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Validate update package exists
if (-not (Test-Path $UpdatePackagePath)) {
    throw "Update package not found: $UpdatePackagePath"
}

# Validate it looks like a valid BedrockAG package
$requiredFiles = @("BedrockAG.dll", "BedrockAG.exe", "web.config")
$missingFiles = @()

foreach ($file in $requiredFiles) {
    if (-not (Test-Path (Join-Path $UpdatePackagePath $file))) {
        $missingFiles += $file
    }
}

if ($missingFiles.Count -gt 0) {
    throw "Update package appears invalid. Missing files: $($missingFiles -join ', ')"
}

Write-Host "Update package validated" -ForegroundColor Green
Write-Host "  Source: $UpdatePackagePath" -ForegroundColor Gray
Write-Host "  Destination: $InstallPath" -ForegroundColor Gray
Write-Host ""

# Define files to EXCLUDE from update (preserve customer data/config)
$excludeFiles = @(
    # Database files (CRITICAL - never overwrite)
    "*.db",
    "*.db-wal",
    "*.db-shm",
    "*.db-journal",
    "bedrock.db",
    "compliance_tracker.db",

    # Configuration files (preserve customer settings)
    "appsettings.json",
    "appsettings.Production.json",
    "appsettings.Development.json",

    # web.config might have customer SSL settings, but usually safe to update
    # Uncomment next line if customers customize web.config
    # "web.config",

    # Log files
    "*.log",

    # Backup files
    "*.backup",
    "*.bak"
)

# Define directories to EXCLUDE
$excludeDirs = @(
    "logs",
    "backups",
    "App_Data"
)

Write-Host "Files excluded from update (will be preserved):" -ForegroundColor Yellow
foreach ($pattern in $excludeFiles) {
    Write-Host "  - $pattern" -ForegroundColor Gray
}
Write-Host ""

# Create temporary exclude list file for robocopy
$excludeListPath = Join-Path $env:TEMP "bedrock_update_exclude.txt"
$excludeFiles | Out-File $excludeListPath -Encoding ASCII

try {
    Write-Host "Applying update..." -ForegroundColor Cyan
    Write-Host ""

    # Build robocopy exclude directory parameter
    $excludeDirParam = if ($excludeDirs.Count -gt 0) { "/XD" } else { "" }

    # Use robocopy to mirror update package to installation, excluding specified files
    # /MIR = Mirror (copy all, remove extra)
    # /XF = Exclude files from file list
    # /XD = Exclude directories
    # /R:3 = Retry 3 times on failure
    # /W:5 = Wait 5 seconds between retries
    # /NP = No progress percentage (cleaner output)
    # /NDL = No directory list
    # /NFL = No file list (comment out for verbose)

    $robocopyArgs = @(
        $UpdatePackagePath,
        $InstallPath,
        "/MIR",
        "/XF", "@$excludeListPath"
    )

    # Add excluded directories if any
    if ($excludeDirs.Count -gt 0) {
        $robocopyArgs += "/XD"
        $robocopyArgs += $excludeDirs
    }

    # Add other options
    $robocopyArgs += @(
        "/R:3",
        "/W:5",
        "/NP",
        "/NDL"
        # Uncomment for detailed file list:
        # "/V"
    )

    Write-Host "Running robocopy..." -ForegroundColor Gray
    Write-Host "  Command: robocopy $($robocopyArgs -join ' ')" -ForegroundColor DarkGray
    Write-Host ""

    # Run robocopy
    $robocopyResult = & robocopy @robocopyArgs

    # Robocopy exit codes:
    # 0 = No files copied (already up to date)
    # 1 = Files copied successfully
    # 2 = Extra files/dirs detected (deleted in mirror mode)
    # 4 = Mismatches detected
    # 8+ = Error occurred
    $exitCode = $LASTEXITCODE

    if ($exitCode -ge 8) {
        Write-Host "Robocopy output:" -ForegroundColor Yellow
        $robocopyResult | ForEach-Object { Write-Host "  $_" -ForegroundColor Gray }
        throw "Robocopy failed with exit code $exitCode"
    }

    # Parse robocopy output for summary
    $copiedFiles = 0
    $copiedDirs = 0
    $deletedFiles = 0

    foreach ($line in $robocopyResult) {
        if ($line -match "^\s+Files\s+:\s+\d+\s+(\d+)") {
            $copiedFiles = [int]$matches[1]
        }
        if ($line -match "^\s+Dirs\s+:\s+\d+\s+(\d+)") {
            $copiedDirs = [int]$matches[1]
        }
    }

    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host "  ✓ FILES UPDATED SUCCESSFULLY" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Green
    Write-Host ""
    Write-Host "Update Summary:" -ForegroundColor Cyan
    Write-Host "  Files copied: $copiedFiles" -ForegroundColor White
    Write-Host "  Directories processed: $copiedDirs" -ForegroundColor White
    Write-Host "  Robocopy exit code: $exitCode" -ForegroundColor Gray
    Write-Host ""

    if ($exitCode -eq 0) {
        Write-Host "  Note: No files needed updating (already current)" -ForegroundColor Yellow
    }

    Write-Host "Preserved files (not overwritten):" -ForegroundColor Cyan
    foreach ($pattern in $excludeFiles) {
        $matchingFiles = Get-ChildItem -Path $InstallPath -Filter $pattern -File -ErrorAction SilentlyContinue
        foreach ($file in $matchingFiles) {
            Write-Host "  ✓ $($file.Name)" -ForegroundColor Green
        }
    }
    Write-Host ""

} catch {
    Write-Host ""
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host "  ✗ FILE UPDATE FAILED" -ForegroundColor Red
    Write-Host "═══════════════════════════════════════════" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    throw

} finally {
    # Clean up temporary exclude list
    if (Test-Path $excludeListPath) {
        Remove-Item $excludeListPath -Force -ErrorAction SilentlyContinue
    }
}
