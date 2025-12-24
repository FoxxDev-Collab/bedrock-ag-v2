# Database Encryption Guide - SQLCipher Implementation

## Overview

BedrockAG implements **database encryption at rest** using SQLCipher to meet ASD STIG SC-28 compliance requirements. This ensures all sensitive compliance data stored in the SQLite database is encrypted using AES-256 encryption.

## Security Details

- **Encryption Algorithm**: AES-256-CBC
- **Key Derivation**: PBKDF2-HMAC-SHA512 (256,000 iterations by default)
- **FIPS 140-2 Compliance**: SQLCipher uses OpenSSL's FIPS-validated crypto module when available
- **Encryption Scope**: Entire database file including all tables, indexes, and metadata

## Configuration

### Connection String Format

```
Data Source=compliance_tracker.db;Password=YourEncryptionKey
```

### Development Environment

**File**: `appsettings.json`
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=compliance_tracker.db;Password=DevEncryptionKey2025!"
  }
}
```

**⚠️ WARNING**: The development password is for local testing only. NEVER use this in production.

### Production Environment

**File**: `appsettings.Production.json`
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=compliance_tracker.db;Password=CHANGE_THIS_PRODUCTION_KEY_ON_INSTALL"
  }
}
```

## Installation Instructions

### For New Installations

1. **Before first run**, edit `appsettings.Production.json`
2. Replace `CHANGE_THIS_PRODUCTION_KEY_ON_INSTALL` with a strong encryption key
3. Run the application - it will automatically create an encrypted database

### Key Requirements

Your encryption key must meet these requirements:
- **Minimum length**: 32 characters (recommended: 64+ characters)
- **Complexity**: Include uppercase, lowercase, numbers, and special characters
- **Uniqueness**: Use a cryptographically random key (use the key generator below)

### Recommended Key Generation

**PowerShell Method** (Windows):
```powershell
# Generate a 64-character random key
-join ((48..57) + (65..90) + (97..122) + (33,35,36,37,38,42,43,45,61,63,64) | Get-Random -Count 64 | ForEach-Object {[char]$_})
```

**C# Method** (use the included utility):
```powershell
dotnet run --project BedrockAG.csproj -- --generate-db-key
```

Example strong key:
```
Zk9pL2mN8vB5qW3xT6yR4hJ7nC1aS0dF9gH8jK2lM5oP4iU3eW6tY1rQ0zA
```

## Migrating Existing Unencrypted Database

If you have an existing unencrypted `compliance_tracker.db` file:

### Option 1: Using SQLCipher CLI Tool

1. **Install SQLCipher CLI**:
   ```powershell
   # Download from https://www.zetetic.net/sqlcipher/
   # Or use chocolatey:
   choco install sqlcipher
   ```

2. **Encrypt Existing Database**:
   ```powershell
   # Backup first!
   copy compliance_tracker.db compliance_tracker_backup.db

   # Encrypt the database
   sqlcipher compliance_tracker.db
   ```

   At the SQLCipher prompt:
   ```sql
   -- Create encrypted copy
   PRAGMA key = 'YourNewEncryptionKey';
   ATTACH DATABASE 'compliance_tracker_encrypted.db' AS encrypted KEY 'YourNewEncryptionKey';
   SELECT sqlcipher_export('encrypted');
   DETACH DATABASE encrypted;
   .exit
   ```

3. **Replace Database**:
   ```powershell
   move compliance_tracker.db compliance_tracker_unencrypted.db
   move compliance_tracker_encrypted.db compliance_tracker.db
   ```

### Option 2: Using .NET Migration Tool

A migration utility is included in the application:

```powershell
# From the application directory
dotnet run --project BedrockAG.csproj -- --encrypt-database --key "YourEncryptionKey"
```

This will:
1. Create a backup of the existing database
2. Export all data
3. Create a new encrypted database with the specified key
4. Import all data
5. Verify data integrity

### Option 3: Fresh Start (No Data Loss if Empty)

If the database has no important data:

1. Delete `compliance_tracker.db`
2. Update the connection string with your encryption key
3. Run the application - it will create a new encrypted database

## Key Management & Security

### Storage Recommendations

**DO**:
- ✅ Store the key in a secure location separate from the database
- ✅ Use environment variables for production deployments
- ✅ Document the key in your organization's password management system (LastPass, KeePass, etc.)
- ✅ Restrict file system permissions on `appsettings.Production.json` (Administrator only)
- ✅ Create encrypted backups of the key
- ✅ Use Windows DPAPI or Azure Key Vault for automated deployments

**DON'T**:
- ❌ Commit encryption keys to version control
- ❌ Store keys in the same location as the database
- ❌ Share keys via email or unencrypted channels
- ❌ Use weak or predictable keys

### File Permissions (Windows)

Restrict access to the configuration file:

```powershell
# Remove inherited permissions
icacls "appsettings.Production.json" /inheritance:r

# Grant access only to Administrators and SYSTEM
icacls "appsettings.Production.json" /grant:r "BUILTIN\Administrators:(F)"
icacls "appsettings.Production.json" /grant:r "NT AUTHORITY\SYSTEM:(F)"
```

### Using Environment Variables (Advanced)

For automated deployments, use environment variables instead of config files:

**Windows Service Environment Variable**:
```powershell
[System.Environment]::SetEnvironmentVariable(
    'ConnectionStrings__DefaultConnection',
    'Data Source=compliance_tracker.db;Password=YourKey',
    [System.EnvironmentVariableTarget]::Machine
)
```

The application will automatically prefer environment variables over config file settings.

## Key Rotation

To rotate encryption keys:

1. **Create encrypted export**:
   ```powershell
   dotnet run --project BedrockAG.csproj -- --backup-database --output backup.db
   ```

2. **Re-encrypt with new key**:
   ```powershell
   dotnet run --project BedrockAG.csproj -- --rekey-database --old-key "OldKey" --new-key "NewKey"
   ```

3. **Update configuration** with the new key

4. **Restart application**

5. **Verify** the application works correctly

6. **Securely delete old backup** using `sdelete` or similar tool

## Backup & Recovery

### Creating Encrypted Backups

```powershell
# Application creates encrypted backups automatically
# Manual backup:
copy compliance_tracker.db backup\compliance_tracker_2025-11-04.db
```

The backup file is encrypted with the same key.

### Restoring from Backup

```powershell
# Stop the application
net stop "BedrockAG"

# Replace database
copy backup\compliance_tracker_2025-11-04.db compliance_tracker.db

# Start the application
net start "BedrockAG"
```

### Disaster Recovery

If you lose the encryption key, **the database cannot be recovered**. This is by design for security.

**Key Loss Prevention**:
1. Store keys in multiple secure locations
2. Include in organizational password vault
3. Document key location in disaster recovery plan
4. Regular backup verification
5. Test recovery procedures annually

## Verification

### Verify Database is Encrypted

**Method 1**: Try to open with standard SQLite (should fail):
```powershell
sqlite3 compliance_tracker.db ".tables"
# Should show: Error: file is not a database
```

**Method 2**: Check file contents (should be binary):
```powershell
# First few bytes should show SQLCipher header, not "SQLite format 3"
Format-Hex compliance_tracker.db | Select-Object -First 5
```

**Method 3**: Application log (check on startup):
```
[INF] Database encryption: ENABLED (SQLCipher AES-256)
```

## Performance Impact

- **Initial encryption**: ~100-500ms for typical database (< 1GB)
- **Query overhead**: ~5-10% slower than unencrypted SQLite
- **Startup time**: Additional ~50ms for key derivation

For this compliance application, the security benefits far outweigh the minimal performance impact.

## Troubleshooting

### Error: "file is not a database" or "file is encrypted or is not a database"

**Cause**: Wrong encryption key or corrupted database

**Solution**:
1. Verify the password in connection string matches the database encryption key
2. Check for typos in `appsettings.Production.json`
3. If migrating, ensure the old database was properly encrypted
4. Restore from backup if database is corrupted

### Error: "SQLitePCL.pretty.SQLiteException: 26"

**Cause**: Database file format issue or encryption mismatch

**Solution**:
1. Delete database and let application recreate it
2. Or restore from known good backup

### Application won't start after encryption

**Cause**: Missing SQLCipher packages

**Solution**:
```powershell
dotnet restore
dotnet build
```

## Compliance Mapping

| STIG Requirement | Implementation |
|-----------------|----------------|
| **SC-28**: Protect data at rest | ✅ AES-256 encryption via SQLCipher |
| **SC-28(1)**: Cryptographic protection | ✅ FIPS 140-2 validated algorithms |
| **IA-5(2)(b)**: Protect authenticators | ✅ Database password stored securely |
| **MP-5**: Media Protection | ✅ Encrypted backup files |

## Additional Resources

- [SQLCipher Documentation](https://www.zetetic.net/sqlcipher/documentation/)
- [NIST SP 800-57: Key Management](https://csrc.nist.gov/publications/detail/sp/800-57-part-1/rev-5/final)
- [NIST SP 800-111: Storage Encryption](https://csrc.nist.gov/publications/detail/sp/800-111/final)

## Support

For issues with database encryption:
1. Check this documentation first
2. Review application logs in `logs/` directory
3. Contact your system administrator
4. For deployment issues, see `INSTALLATION.md`

---

**Last Updated**: 2025-11-04
**STIG Compliance**: SC-28, SC-28(1), IA-5(2)(b), MP-5
