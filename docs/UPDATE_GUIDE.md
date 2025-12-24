# BedrockAG Update Guide
**For Air-Gapped IIS Deployments**

Version 1.0.0 | Foxx Cyber LLC

---

## Table of Contents
1. [Overview](#overview)
2. [Before You Begin](#before-you-begin)
3. [Update Process](#update-process)
4. [Verification](#verification)
5. [Rollback Procedure](#rollback-procedure)
6. [Troubleshooting](#troubleshooting)

---

## Overview

### What This Guide Covers
This guide walks you through applying updates to BedrockAG in an air-gapped (disconnected) environment. The update process is designed to be safe, with automatic backups and rollback capability.

### Update Process Summary
1. Transfer update package to air-gapped system (USB drive)
2. Verify package integrity (checksums)
3. Run automated update script
4. Test application functionality
5. (If needed) Rollback to previous version

### Estimated Time
- **Transfer + Preparation**: 5-10 minutes
- **Update Execution**: 2-5 minutes
- **Verification**: 5 minutes
- **Total**: 15-20 minutes

### Prerequisites
- **Administrator access** to Windows server
- **IIS installed** with BedrockAG already deployed
- **USB drive** or other offline transfer method
- **Sufficient disk space** (2x database size + 500MB)

---

## Before You Begin

### Step 1: Review Release Notes
Open `RELEASE_NOTES.txt` in the update package and review:
- ✅ What's new in this version
- ✅ Any breaking changes
- ✅ Known issues
- ✅ Special instructions

### Step 2: Schedule Maintenance Window
- **Recommended**: During off-hours or planned maintenance
- **Expected downtime**: 2-5 minutes
- **Notify users**: Application will be unavailable briefly

### Step 3: Check System Requirements
Open PowerShell as Administrator and verify:

```powershell
# Check Windows version
systeminfo | findstr /B /C:"OS Name" /C:"OS Version"

# Check available disk space
Get-PSDrive C | Select-Object Used,Free

# Check IIS is installed
Get-Module -ListAvailable WebAdministration

# Check current BedrockAG version
# Navigate to: C:\inetpub\wwwroot\BedrockAG
# Right-click BedrockAG.dll → Properties → Details → Product Version
```

### Step 4: Backup Current Database (Optional but Recommended)

Even though the update process creates automatic backups, you may want a manual backup:

```powershell
# Stop app pool
Import-Module WebAdministration
Stop-WebAppPool -Name "BedrockAG"

# Wait a few seconds
Start-Sleep -Seconds 5

# Create manual backup
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backupPath = "C:\BedrockAG_Manual_Backup_$timestamp"
New-Item -Path $backupPath -ItemType Directory

# Copy database
Copy-Item "C:\inetpub\wwwroot\BedrockAG\compliance_tracker.db" $backupPath

# Copy configuration
Copy-Item "C:\inetpub\wwwroot\BedrockAG\appsettings.json" $backupPath
Copy-Item "C:\inetpub\wwwroot\BedrockAG\appsettings.Production.json" $backupPath

# Restart app pool
Start-WebAppPool -Name "BedrockAG"

Write-Host "Manual backup created at: $backupPath"
```

---

## Update Process

### Step 1: Transfer Update Package

#### On Internet-Connected Machine (Foxx Cyber LLC workstation):
1. Download update package: `BedrockAG-Update-v1.1.0.zip`
2. Verify SHA256 checksum matches provided value
3. Copy to USB drive

#### On Air-Gapped Server:
1. Insert USB drive
2. Copy ZIP file to local drive (e.g., `D:\Updates\`)
3. Extract ZIP file:
   ```powershell
   # Extract update package
   Expand-Archive -Path "D:\Updates\BedrockAG-Update-v1.1.0.zip" `
                  -DestinationPath "D:\Updates\BedrockAG-Update-v1.1.0"
   ```

### Step 2: Verify Package Integrity

```powershell
# Navigate to update package
cd "D:\Updates\BedrockAG-Update-v1.1.0"

# Verify checksum file exists
Get-Content .\CHECKSUMS.txt

# Calculate SHA256 of critical files
Get-FileHash .\publish\BedrockAG.dll -Algorithm SHA256
Get-FileHash .\publish\BedrockAG.exe -Algorithm SHA256

# Compare with CHECKSUMS.txt values
# They should match EXACTLY
```

**STOP if checksums don't match!** This could indicate:
- Corrupted file transfer
- Incomplete download
- Potential security issue

### Step 3: Run Update Script

**⚠️ IMPORTANT: This step requires Administrator privileges**

```powershell
# Open PowerShell as Administrator
# Right-click PowerShell icon → "Run as Administrator"

# Navigate to update package
cd "D:\Updates\BedrockAG-Update-v1.1.0"

# Run master update script
.\update-scripts\master-update.ps1 -UpdatePackagePath ".\publish"
```

### Step 4: Monitor Update Progress

The script will automatically:

#### [1/7] Pre-Update Validation
```
Checking administrator privileges...
Checking IIS Application Pool...
Checking installation path...
Checking database...
Checking disk space...
Checking configuration...
```

**Expected**: All checks should pass (green checkmarks)
**If fails**: Review error message and resolve issue before continuing

#### [2/7] Creating Backup
```
Stopping IIS Application Pool...
Backing up database...
Backing up configuration...
Backing up application binaries...
Creating backup manifest...
```

**Expected**: Backup path displayed (e.g., `C:\BedrockAG_Backups\backup_20250107_143052`)
**IMPORTANT**: Note this path - needed for rollback if issues occur

#### [3/7] Stopping Application
```
Stopping app pool...
Waiting for process to fully stop...
```

**Expected**: App pool stops cleanly
**If hangs**: Wait 30 seconds; script will continue

#### [4/7] Applying Update Files
```
Running robocopy...
Files copied: XX
Directories processed: XX
```

**Expected**: Files copied successfully
**Note**: Database and configuration files are EXCLUDED (preserved)

#### [5/7] Starting Application
```
Starting app pool...
Waiting for application to initialize...
(Database migrations will run automatically)
```

**Expected**: App responds within 60 seconds
**This is when migrations run**: First startup may take longer

#### [6/7] Post-Update Verification
```
Checking IIS Application Pool...
Checking database...
Checking application files...
Testing application endpoints...
Checking Windows Event Log...
Checking disk space...
```

**Expected**: All checks pass or warnings only
**If critical errors**: Consider rollback

#### [7/7] Cleanup
```
Cleaning up old backups...
```

**Expected**: Backups older than 30 days removed

### Step 5: Review Results

#### Success Output:
```
╔═══════════════════════════════════════════╗
║      UPDATE COMPLETED SUCCESSFULLY       ║
╚═══════════════════════════════════════════╝

Update Summary:
  Status: SUCCESS
  Duration: 3m 24s
  Completed: 2025-01-07 14:32:15
  Backup: C:\BedrockAG_Backups\backup_20250107_143052
  Installation: C:\inetpub\wwwroot\BedrockAG

Next Steps:
  1. Test application functionality
  2. Check application URL: http://localhost
  3. Verify critical features work as expected
  4. If issues occur, rollback: .\rollback.ps1 -BackupPath "..."
```

---

## Verification

### Step 1: Access Application

1. Open web browser
2. Navigate to: `http://localhost` (or your custom URL)
3. Expected: BedrockAG login page displays

### Step 2: Login and Test

1. Login with admin credentials
2. Expected: Dashboard loads successfully

### Step 3: Test Critical Functions

Test these key features:

#### Asset Management
- [ ] View Assets page loads
- [ ] Create new asset (if permitted)
- [ ] Search/filter works

#### STIG Library
- [ ] STIG Library page loads
- [ ] Search STIGs works
- [ ] View STIG details works

#### Scan Results
- [ ] Asset Results page loads
- [ ] View existing checklists
- [ ] Import scan data (test with small file)

#### Reports
- [ ] POAMs page loads
- [ ] STPs page loads
- [ ] Data displays correctly

### Step 4: Check Version

Verify new version is deployed:

**Method 1: Application**
- Navigate to Settings or About page (if available)
- Check version number

**Method 2: File System**
1. Navigate to `C:\inetpub\wwwroot\BedrockAG`
2. Right-click `BedrockAG.dll`
3. Properties → Details → Product Version
4. Should show new version (e.g., 1.1.0)

**Method 3: Database**
```powershell
# Using SQLite CLI (if installed)
sqlite3 "C:\inetpub\wwwroot\BedrockAG\compliance_tracker.db"
# In SQLite prompt:
SELECT Version, DeployedDate, IsCurrent FROM ApplicationVersions WHERE IsCurrent = 1;
```

### Step 5: Check Event Logs

```powershell
# Check for errors after update
Get-EventLog -LogName Application `
             -After (Get-Date).AddMinutes(-15) `
             -EntryType Error `
             -Source "*IIS*","*ASP*" |
Select-Object TimeGenerated, Source, Message |
Format-Table -AutoSize
```

**Expected**: No critical errors
**Acceptable**: Warnings about app pool restart

---

## Rollback Procedure

### When to Rollback

Rollback if you encounter:
- ❌ Application won't start
- ❌ Critical features broken
- ❌ Database errors
- ❌ Performance issues
- ❌ Any blocking issues

### How to Rollback

**⚠️ This will restore previous version and replace current database**

```powershell
# 1. Open PowerShell as Administrator
cd "D:\Updates\BedrockAG-Update-v1.1.0"

# 2. Run rollback script with backup path from update
.\update-scripts\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_20250107_143052"

# 3. Confirm when prompted
# Type: YES

# 4. Wait for rollback to complete
# Expected duration: 1-2 minutes
```

### Rollback Process

The rollback script will:
1. Stop IIS app pool
2. Restore database from backup
3. Restore configuration from backup
4. Restore previous binaries
5. Start IIS app pool
6. Run verification checks

### After Rollback

1. Test application (same steps as verification)
2. Confirm previous version is restored
3. Contact Foxx Cyber LLC support with details:
   - Update version attempted
   - Error messages encountered
   - Event log entries
   - Backup path used

---

## Troubleshooting

### Update Script Won't Run

**Error**: "Running scripts is disabled on this system"

**Solution**:
```powershell
# Check execution policy
Get-ExecutionPolicy

# Temporarily allow scripts (in Administrator PowerShell)
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope Process

# Run update script
.\update-scripts\master-update.ps1 -UpdatePackagePath ".\publish"
```

---

### Validation Fails

**Error**: "Insufficient disk space"

**Solution**:
```powershell
# Check disk space
Get-PSDrive C | Select-Object Used,Free

# Free up space or change backup location
.\update-scripts\master-update.ps1 `
    -UpdatePackagePath ".\publish" `
    -BackupRoot "D:\Backups"
```

---

### Application Won't Start

**Symptoms**: App pool starts but application doesn't respond

**Steps**:
1. Check Event Viewer for errors
2. Check IIS logs: `C:\inetpub\wwwroot\BedrockAG\logs\`
3. Verify database file exists and isn't corrupted
4. Try restarting app pool:
   ```powershell
   Import-Module WebAdministration
   Restart-WebAppPool -Name "BedrockAG"
   ```
5. If still failing, rollback to previous version

---

### Database Errors After Update

**Symptoms**: "Database is locked" or "Cannot open database"

**Possible Causes**:
- Migration failed mid-execution
- Database file corrupted
- Permissions issue

**Solution**:
```powershell
# 1. Stop app pool
Stop-WebAppPool -Name "BedrockAG"
Start-Sleep -Seconds 5

# 2. Check database file exists
Test-Path "C:\inetpub\wwwroot\BedrockAG\compliance_tracker.db"

# 3. Check file size (should be > 0)
(Get-Item "C:\inetpub\wwwroot\BedrockAG\compliance_tracker.db").Length / 1MB

# 4. If corrupted, rollback to restore database from backup
.\update-scripts\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_YYYYMMDD_HHMMSS"
```

---

### Performance Issues After Update

**Symptoms**: Application is slow or unresponsive

**Steps**:
1. Check server resources (CPU, RAM, Disk)
2. Restart IIS app pool
3. Check Event Viewer for repeated errors
4. Review new features in RELEASE_NOTES for performance notes
5. If unusable, consider rollback

---

### "Access Denied" Errors

**Symptoms**: Update script fails with permission errors

**Solutions**:
```powershell
# Verify running as Administrator
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
# Should return: True

# Check app pool identity has permissions
# IIS Manager → Application Pools → BedrockAG → Advanced Settings
# Identity should be: ApplicationPoolIdentity

# Verify NTFS permissions on installation folder
icacls "C:\inetpub\wwwroot\BedrockAG"
# Should include: IIS AppPool\BedrockAG:(OI)(CI)(F)
```

---

## Getting Help

### Before Contacting Support

Gather this information:
1. **Update version** attempted (e.g., v1.1.0)
2. **Current version** before update
3. **Error messages** (exact text or screenshots)
4. **Event Log entries** from Application log
5. **Backup path** from update attempt
6. **Steps to reproduce** the issue

### Contact Information

**Foxx Cyber LLC Support**
- Include all gathered information above
- Attach relevant log files (if possible)
- Specify if air-gapped (limited remote support options)

### Emergency Rollback

If application is down and you need immediate recovery:

```powershell
# Find most recent backup
Get-ChildItem "C:\BedrockAG_Backups" | Sort-Object CreationTime -Descending | Select-Object -First 1

# Rollback to that backup
$latestBackup = (Get-ChildItem "C:\BedrockAG_Backups" | Sort-Object CreationTime -Descending | Select-Object -First 1).FullName
.\update-scripts\rollback.ps1 -BackupPath $latestBackup
```

---

## Appendix

### A. Manual Backup Procedure

If automated backup fails, manual process:

```powershell
# Create backup folder
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backup = "C:\BedrockAG_Manual_Backup_$timestamp"
New-Item -Path $backup -ItemType Directory

# Stop app pool
Import-Module WebAdministration
Stop-WebAppPool -Name "BedrockAG"
Start-Sleep -Seconds 5

# Copy database
Copy-Item "C:\inetpub\wwwroot\BedrockAG\compliance_tracker.db*" $backup

# Copy config
Copy-Item "C:\inetpub\wwwroot\BedrockAG\appsettings*.json" $backup
Copy-Item "C:\inetpub\wwwroot\BedrockAG\web.config" $backup

# Start app pool
Start-WebAppPool -Name "BedrockAG"
```

### B. Update Package Contents

Valid update package must contain:

```
BedrockAG-Update-vX.X.X/
├── update-scripts/      # PowerShell automation
├── publish/             # Application binaries
├── RELEASE_NOTES.txt    # Change documentation
├── CHECKSUMS.txt        # File integrity hashes
└── README.txt           # Quick reference
```

### C. Database Encryption

BedrockAG uses SQLCipher for database encryption:
- Password stored in: `appsettings.Production.json`
- Connection string: `Data Source=compliance_tracker.db;Password=YourPassword`
- **CRITICAL**: Preserve password during updates
- Lost password = **unrecoverable database**

### D. Version Numbering

BedrockAG follows semantic versioning:
- **1.0.0** = Major.Minor.Patch
- **Major**: Breaking changes
- **Minor**: New features (backward compatible)
- **Patch**: Bug fixes only

Example:
- 1.0.0 → 1.0.1 = Bug fix (safe, low risk)
- 1.0.0 → 1.1.0 = New features (test carefully)
- 1.0.0 → 2.0.0 = Major changes (review extensively)

---

**Document Version**: 1.0.0
**Last Updated**: 2025-01-07
**Author**: Foxx Cyber LLC
**For BedrockAG**: 1.0.0 and later

