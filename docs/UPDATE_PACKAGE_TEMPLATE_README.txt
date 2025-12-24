═══════════════════════════════════════════════════════════════
  BedrockAG Update Package - Version X.X.X
  Foxx Cyber LLC
═══════════════════════════════════════════════════════════════

QUICK START (Air-Gapped Systems)
─────────────────────────────────

1. TRANSFER THIS PACKAGE
   - Copy entire folder to target server via USB drive
   - Extract to local drive (e.g., D:\Updates\)

2. VERIFY INTEGRITY
   - Compare checksums in CHECKSUMS.txt
   - Ensure all files transferred correctly

3. RUN UPDATE (as Administrator)
   PowerShell:
   > cd "D:\Updates\BedrockAG-Update-vX.X.X"
   > .\update-scripts\master-update.ps1 -UpdatePackagePath ".\publish"

4. TEST APPLICATION
   - Browse to: http://localhost
   - Login and verify critical functions work
   - Check version updated successfully

5. IF ISSUES OCCUR
   - Automatic rollback: Use backup path from step 3
   - Manual rollback:
     > .\update-scripts\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_YYYYMMDD_HHMMSS"

═══════════════════════════════════════════════════════════════
  IMPORTANT INFORMATION
═══════════════════════════════════════════════════════════════

WHAT'S NEW IN THIS VERSION
──────────────────────────
See RELEASE_NOTES.txt for detailed change list

REQUIREMENTS
────────────
- BedrockAG vX.X.X or later already installed
- Windows Server with IIS
- Administrator access
- Disk space: [Calculate: 2x database size + 500MB]
- Estimated downtime: 2-5 minutes

SAFETY FEATURES
───────────────
✓ Automatic backup before any changes
✓ Database and configuration preserved
✓ Rollback capability if update fails
✓ Verification checks after update
✓ Detailed logging and error handling

YOUR DATA IS SAFE
─────────────────
✓ Database is NEVER overwritten
✓ Configuration settings preserved
✓ Automatic timestamped backups
✓ SQLCipher encryption maintained

═══════════════════════════════════════════════════════════════
  PACKAGE CONTENTS
═══════════════════════════════════════════════════════════════

This package contains:

/update-scripts/
  master-update.ps1    - Main update orchestration script
  validate.ps1         - Pre-update system validation
  backup.ps1           - Create comprehensive backup
  update-files.ps1     - Apply new application files
  verify.ps1           - Post-update verification
  rollback.ps1         - Restore from backup
  README.md            - Detailed script documentation

/publish/
  BedrockAG.dll        - Main application assembly
  BedrockAG.exe        - Application executable
  [other DLLs]         - Dependencies
  web.config           - IIS configuration
  /wwwroot/            - Static files (CSS, JS, images)

RELEASE_NOTES.txt      - What's new, breaking changes, known issues
CHECKSUMS.txt          - SHA256 hashes for integrity verification
UPDATE_GUIDE.md        - Complete update instructions with troubleshooting
README.txt             - This file (quick reference)

═══════════════════════════════════════════════════════════════
  CHECKSUM VERIFICATION
═══════════════════════════════════════════════════════════════

ALWAYS verify file integrity after transfer:

PowerShell:
> Get-FileHash .\publish\BedrockAG.dll -Algorithm SHA256

Compare result with CHECKSUMS.txt

Critical files to verify:
  ✓ BedrockAG.dll
  ✓ BedrockAG.exe
  ✓ [other critical DLLs]

If checksums DON'T MATCH:
  ✗ DO NOT PROCEED
  ✗ Re-transfer files
  ✗ Check for corruption

═══════════════════════════════════════════════════════════════
  PRE-UPDATE CHECKLIST
═══════════════════════════════════════════════════════════════

Before running update, verify:

□ RELEASE_NOTES.txt reviewed
□ Maintenance window scheduled
□ Users notified of brief downtime
□ Running as Administrator
□ Checksums verified (see above)
□ Sufficient disk space available
□ No active user sessions
□ Manual backup created (optional but recommended)

═══════════════════════════════════════════════════════════════
  TROUBLESHOOTING
═══════════════════════════════════════════════════════════════

COMMON ISSUES
─────────────

"Access Denied"
  → Run PowerShell as Administrator
  → Right-click PowerShell → "Run as Administrator"

"Scripts disabled"
  → Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope Process
  → Then re-run update script

"Insufficient disk space"
  → Free up space or use different backup location:
  → master-update.ps1 -UpdatePackagePath ".\publish" -BackupRoot "D:\Backups"

"App pool not found"
  → Use custom app pool name:
  → master-update.ps1 -UpdatePackagePath ".\publish" -AppPoolName "YourAppPoolName"

"Update failed"
  → Automatic backup was created
  → Note backup path from update output
  → Run rollback: .\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_YYYYMMDD_HHMMSS"

Application won't start after update
  → Check Event Viewer (Application log)
  → Check IIS logs: C:\inetpub\wwwroot\BedrockAG\logs\
  → Try app pool restart: Restart-WebAppPool -Name "BedrockAG"
  → If still failing: Rollback to previous version

═══════════════════════════════════════════════════════════════
  GETTING HELP
═══════════════════════════════════════════════════════════════

BEFORE CONTACTING SUPPORT, GATHER:
  1. Update version (this package: vX.X.X)
  2. Previous version (check BedrockAG.dll properties)
  3. Error messages (exact text or screenshot)
  4. Event Log entries (Application log, last 15 minutes)
  5. Backup path from update attempt
  6. Whether rollback was attempted and result

CONTACT:
  Foxx Cyber LLC Support
  [Include gathered information in support request]

EMERGENCY ROLLBACK:
  If application is down and needs immediate recovery:

  PowerShell (as Administrator):
  > cd "D:\Updates\BedrockAG-Update-vX.X.X"
  > $backup = (Get-ChildItem "C:\BedrockAG_Backups" | Sort-Object CreationTime -Descending | Select-Object -First 1).FullName
  > .\update-scripts\rollback.ps1 -BackupPath $backup

═══════════════════════════════════════════════════════════════
  DETAILED DOCUMENTATION
═══════════════════════════════════════════════════════════════

Complete documentation included in this package:

  UPDATE_GUIDE.md
    - Step-by-step update instructions
    - Screenshots and detailed explanations
    - Verification procedures
    - Comprehensive troubleshooting

  update-scripts/README.md
    - Detailed script usage
    - Parameter reference
    - Manual procedures
    - Advanced operations

  RELEASE_NOTES.txt
    - What's new in this version
    - Breaking changes
    - Known issues
    - Migration notes

═══════════════════════════════════════════════════════════════
  SECURITY NOTES
═══════════════════════════════════════════════════════════════

DATABASE ENCRYPTION
  - BedrockAG uses SQLCipher (STIG SC-28 compliance)
  - Password stored in: appsettings.Production.json
  - CRITICAL: Password must be preserved during updates
  - Lost password = unrecoverable database!

BACKUP SECURITY
  - Backups contain encrypted database (still encrypted)
  - Store backups securely
  - Consider BitLocker/EFS for backup folder
  - Transfer via secure methods only

AIR-GAP CONSIDERATIONS
  - This package designed for offline transfer
  - Verify checksums after transfer (corruption detection)
  - No internet required during update
  - All dependencies included

═══════════════════════════════════════════════════════════════
  UPDATE PROCESS OVERVIEW
═══════════════════════════════════════════════════════════════

The master update script performs these steps automatically:

[1/7] PRE-UPDATE VALIDATION
  ✓ Check administrator privileges
  ✓ Verify IIS and app pool
  ✓ Validate database accessibility
  ✓ Confirm sufficient disk space
  ✓ Check configuration files

[2/7] CREATE BACKUP
  ✓ Stop IIS app pool
  ✓ Backup database (encrypted)
  ✓ Backup configuration files
  ✓ Backup application binaries
  ✓ Create manifest for tracking

[3/7] STOP APPLICATION
  ✓ Gracefully stop IIS app pool
  ✓ Wait for process to fully exit
  ✓ Release all file locks

[4/7] APPLY UPDATE FILES
  ✓ Copy new application binaries
  ✓ PRESERVE database (not overwritten)
  ✓ PRESERVE configuration (not overwritten)
  ✓ Update only code files

[5/7] START APPLICATION
  ✓ Start IIS app pool
  ✓ Database migrations run automatically
  ✓ Wait for application to initialize

[6/7] VERIFY DEPLOYMENT
  ✓ Check app pool status
  ✓ Test HTTP endpoints
  ✓ Verify database integrity
  ✓ Check Event Log for errors
  ✓ Validate disk space

[7/7] CLEANUP
  ✓ Remove backups older than 30 days
  ✓ Display update summary
  ✓ Provide rollback instructions if needed

═══════════════════════════════════════════════════════════════

THANK YOU FOR USING BEDROCKAG

For questions, issues, or support:
Contact Foxx Cyber LLC

This software is designed for compliance tracking and security
testing in air-gapped environments. Always test updates in a
lab environment before applying to production systems.

═══════════════════════════════════════════════════════════════
Package Version: X.X.X
Package Date: YYYY-MM-DD
Author: Foxx Cyber LLC
Compatible With: BedrockAG X.X.X and later
═══════════════════════════════════════════════════════════════
