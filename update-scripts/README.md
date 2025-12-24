# BedrockAG Update Scripts

This folder contains PowerShell scripts for safely updating BedrockAG deployments in air-gapped environments.

## 📁 Scripts Overview

| Script | Purpose | Run When |
|--------|---------|----------|
| **master-update.ps1** | ⭐ Main update script | Apply updates to BedrockAG |
| validate.ps1 | Pre-update validation | Before manual operations |
| backup.ps1 | Create comprehensive backup | Before any manual changes |
| update-files.ps1 | Apply update files | Called by master-update.ps1 |
| verify.ps1 | Post-update verification | After update or rollback |
| rollback.ps1 | Restore from backup | When update fails |

## 🚀 Quick Start

### Apply Update (Recommended Method)

```powershell
# 1. Transfer update ZIP to air-gapped system via USB
# 2. Extract ZIP to local drive
# 3. Open PowerShell as Administrator
# 4. Navigate to update package
cd "D:\Updates\BedrockAG-Update-v1.1.0"

# 5. Run master update script
.\update-scripts\master-update.ps1 -UpdatePackagePath ".\publish"
```

That's it! The master script handles everything:
- ✅ Validates system is ready
- ✅ Creates timestamped backup
- ✅ Stops IIS safely
- ✅ Updates files (preserves database)
- ✅ Starts IIS (migrations run automatically)
- ✅ Verifies successful deployment
- ✅ Cleans up old backups

## 🛡️ Safety Features

### Automatic Backup
Every update creates a timestamped backup before making changes:
```
C:\BedrockAG_Backups\
  └── backup_20250107_143052\
      ├── compliance_tracker.db     (your data)
      ├── config\                   (your settings)
      ├── binaries\                 (previous version)
      ├── manifest.json
      └── README.txt
```

### Database Safety
- ✅ **Never overwrites database** - Your data is sacred
- ✅ **Never overwrites config** - Your settings preserved
- ✅ **Encrypted database** - SQLCipher encryption maintained
- ✅ **Only updates binaries** - New code, existing data

### Rollback Capability
If update fails, restore previous version in seconds:
```powershell
.\update-scripts\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_20250107_143052"
```

## 📋 Detailed Usage

### Master Update (Full Workflow)
```powershell
# Basic usage
.\master-update.ps1 -UpdatePackagePath ".\publish"

# With auto-rollback on failure
.\master-update.ps1 -UpdatePackagePath ".\publish" -AutoRollback

# Custom installation path
.\master-update.ps1 -UpdatePackagePath ".\publish" -InstallPath "D:\MyApps\BedrockAG"
```

### Individual Scripts

#### Pre-Update Validation
```powershell
.\validate.ps1
# Checks:
# - Administrator privileges
# - IIS availability
# - App pool exists
# - Database accessible
# - Sufficient disk space
# - Configuration files present
```

#### Manual Backup
```powershell
# Create backup before manual changes
.\backup.ps1

# With app pool stop for clean backup
.\backup.ps1 -StopAppPool

# Custom backup location
.\backup.ps1 -BackupRoot "D:\Backups"
```

#### Apply Files Only (Advanced)
```powershell
# If you need to manually apply files without full workflow
.\update-files.ps1 -UpdatePackagePath ".\publish"
```

#### Verification
```powershell
# Run health checks
.\verify.ps1

# Custom URL for testing
.\verify.ps1 -BaseUrl "http://localhost:8080"
```

#### Rollback
```powershell
# Restore from specific backup
.\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_20250107_143052"
```

## 🎯 Update Package Structure

Update packages should have this structure:

```
BedrockAG-Update-v1.1.0/
├── update-scripts/          # This folder!
│   ├── master-update.ps1
│   ├── validate.ps1
│   ├── backup.ps1
│   ├── update-files.ps1
│   ├── verify.ps1
│   └── rollback.ps1
├── publish/                 # Application binaries
│   ├── BedrockAG.dll
│   ├── BedrockAG.exe
│   ├── *.dll
│   ├── web.config
│   └── wwwroot/
├── RELEASE_NOTES.txt        # What changed
├── CHECKSUMS.txt            # SHA256 hashes
└── README.txt               # Quick start guide
```

## ⚙️ Parameters Reference

### Common Parameters
All scripts support these parameters:

| Parameter | Default | Description |
|-----------|---------|-------------|
| -InstallPath | C:\inetpub\wwwroot\BedrockAG | BedrockAG installation location |
| -AppPoolName | BedrockAG | IIS Application Pool name |
| -BackupRoot | C:\BedrockAG_Backups | Backup storage location |

### Master-Update Specific
| Parameter | Default | Description |
|-----------|---------|-------------|
| -UpdatePackagePath | (required) | Path to update package |
| -SkipBackup | $false | Skip backup (NOT RECOMMENDED) |
| -SkipValidation | $false | Skip validation (NOT RECOMMENDED) |
| -AutoRollback | $false | Auto-rollback on verification failure |

## 🔧 Troubleshooting

### Update Failed - What Now?

1. **Check the error message** - Often tells you exactly what's wrong
2. **Review Event Viewer** - Application log may have details
3. **Try rollback** - Restore previous working version:
   ```powershell
   .\rollback.ps1 -BackupPath "C:\BedrockAG_Backups\backup_YYYYMMDD_HHMMSS"
   ```
4. **Check IIS** - Ensure app pool is started
5. **Verify database** - Ensure file exists and isn't corrupted

### Common Issues

#### "Access Denied"
- **Cause**: Not running as Administrator
- **Fix**: Right-click PowerShell → "Run as Administrator"

#### "App pool not found"
- **Cause**: Custom app pool name or installation
- **Fix**: Use `-AppPoolName` parameter with correct name

#### "Database locked"
- **Cause**: IIS app pool still running
- **Fix**: Stop app pool first, or let scripts handle it

#### "Insufficient disk space"
- **Cause**: Need 2x database size + 500MB for update
- **Fix**: Free up disk space or use different drive for backups

#### "Update package invalid"
- **Cause**: Wrong folder or corrupt download
- **Fix**: Re-extract update ZIP, ensure `BedrockAG.dll` exists

### Manual Recovery

If automated rollback fails, manual steps:

1. Stop IIS app pool
2. Copy database from backup:
   ```powershell
   Copy-Item "C:\BedrockAG_Backups\backup_XXX\compliance_tracker.db" `
             "C:\inetpub\wwwroot\BedrockAG\" -Force
   ```
3. Copy config from backup:
   ```powershell
   Copy-Item "C:\BedrockAG_Backups\backup_XXX\config\*" `
             "C:\inetpub\wwwroot\BedrockAG\" -Force
   ```
4. Copy binaries from backup:
   ```powershell
   Copy-Item "C:\BedrockAG_Backups\backup_XXX\binaries\*" `
             "C:\inetpub\wwwroot\BedrockAG\" -Force
   ```
5. Start IIS app pool

## 📊 Version Tracking

BedrockAG automatically tracks versions in the database:
- **Version**: 1.0.0, 1.1.0, etc.
- **Deployment Date**: When update was applied
- **Migration Version**: Latest database schema migration
- **Installation Type**: IIS, Windows Service, or Docker

View current version:
1. Check database: `ApplicationVersions` table
2. Check assembly: Right-click `BedrockAG.dll` → Properties → Details

## 🔒 Security Notes

### Database Encryption
- BedrockAG uses **SQLCipher** for database encryption (STIG SC-28 compliance)
- Encryption password is in `appsettings.Production.json`
- **CRITICAL**: Password must be preserved during updates
- Lost password = unrecoverable database!

### Backup Security
- Backups include encrypted database (still encrypted)
- Store backups securely (contain sensitive data)
- Consider encrypting backup folder with BitLocker/EFS
- Transfer backups via secure methods only

## 📝 Best Practices

1. **Always test updates in lab first**
2. **Create backup before ANY manual changes**
3. **Verify backup completed successfully**
4. **Note backup path before starting update**
5. **Test application after update**
6. **Keep last 30 days of backups** (automatic)
7. **Document any custom settings**
8. **Transfer updates via USB in air-gapped environments**
9. **Verify checksums after file transfer**

## 🆘 Support

If you encounter issues:
1. Check `RELEASE_NOTES.txt` for known issues
2. Review Event Viewer (Application log)
3. Check IIS logs: `C:\inetpub\wwwroot\BedrockAG\logs`
4. Collect backup path and error messages
5. Contact Foxx Cyber LLC support with details

## 📖 Additional Documentation

- `UPDATE_GUIDE.md` - Detailed update procedures with screenshots
- `ROLLBACK_GUIDE.md` - Recovery procedures
- `IIS-DEPLOYMENT.md` - IIS deployment guide
- `RELEASE_NOTES.txt` - Changes in each version

---

**Version**: 1.0.0
**Author**: Foxx Cyber LLC
**Compatible With**: BedrockAG 1.0.0 and later
