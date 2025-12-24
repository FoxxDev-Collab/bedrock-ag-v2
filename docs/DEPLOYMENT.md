# BedrockAG Deployment Guide
## Air-Gapped Windows Server 2019/2022 Deployment

Version: 1.0
Last Updated: 2025-10-22

---

## Table of Contents
1. [Overview](#overview)
2. [System Requirements](#system-requirements)
3. [Pre-Deployment Checklist](#pre-deployment-checklist)
4. [Building the Deployment Package](#building-the-deployment-package)
5. [Installing on Air-Gapped Server](#installing-on-air-gapped-server)
6. [First-Time Setup](#first-time-setup)
7. [Service Management](#service-management)
8. [Backup and Recovery](#backup-and-recovery)
9. [Troubleshooting](#troubleshooting)
10. [Uninstallation](#uninstallation)

---

## Overview

BedrockAG is deployed as a **single-file, self-contained executable** that runs as a Windows Service. This deployment model is specifically designed for **air-gapped environments** and requires:
- ✅ No .NET runtime installation
- ✅ No internet connectivity
- ✅ Minimal dependencies
- ✅ Simple USB-stick deployment

---

## System Requirements

### Target Server (Air-Gapped)
- **Operating System:** Windows Server 2019/2022 (64-bit)
- **RAM:** 4 GB minimum, 8 GB recommended
- **Disk Space:** 500 MB minimum, 2 GB recommended
- **CPU:** 2 cores minimum, 4 cores recommended
- **Network:** Internal network access (for users to connect)

### Build Machine (Internet-Connected)
- **Operating System:** Windows 10/11 or Windows Server
- **SDK:** .NET 9.0 SDK installed
- **Tools:** PowerShell 5.1 or higher
- **Git:** (if building from source)

---

## Pre-Deployment Checklist

### On Build Machine
- [ ] .NET 9.0 SDK installed
- [ ] Source code downloaded/cloned
- [ ] All security fixes applied (see [SECURITY_TODO.md](SECURITY_TODO.md))
- [ ] Database migrations consolidated
- [ ] `appsettings.Production.json` configured

### On Target Server
- [ ] Windows Server 2019/2022 installed and updated
- [ ] Administrator access available
- [ ] Firewall rules documented (if needed)
- [ ] HTTPS certificate available (if using custom cert)
- [ ] Backup storage configured

---

## Building the Deployment Package

### Step 1: Prepare Source Code
On your **internet-connected build machine**:

```powershell
# Navigate to project directory
cd "D:\Dev Projects\Cyber_Team_Compliance_Suite"

# Ensure latest code is pulled (if using Git)
git pull
```

### Step 2: Run Build Script
```powershell
# Run the publish script
.\publish.bat
```

The script will:
1. Clean previous builds
2. Restore NuGet packages
3. Compile single-file executable (~100-150 MB)
4. Create `deploy` folder with all necessary files

### Step 3: Verify Build Output
Check that `deploy` folder contains:
```
deploy/
├── BedrockAG.exe                    (main executable)
├── appsettings.json                 (default config)
├── appsettings.Production.json      (production config)
├── wwwroot/                         (static files: CSS, JS, images)
├── install-service.ps1              (installation script)
├── uninstall-service.ps1            (uninstall script)
├── DEPLOYMENT.md                    (this file)
└── SECURITY_TODO.md                 (security documentation)
```

### Step 4: Transfer to Air-Gapped Server
**Option A: USB Drive**
1. Copy entire `deploy` folder to USB drive
2. Physically transport to air-gapped server
3. Copy from USB to server (e.g., `C:\BedrockAG\`)

**Option B: Network Transfer (if available)**
1. Use internal file share
2. Copy `deploy` folder to server

---

## Installing on Air-Gapped Server

### Step 1: Prepare Installation Directory
```powershell
# On the air-gapped server, open PowerShell as Administrator

# Create installation directory
New-Item -Path "C:\BedrockAG" -ItemType Directory -Force

# Copy deployment files to installation directory
Copy-Item -Path "E:\deploy\*" -Destination "C:\BedrockAG\" -Recurse
# (Adjust E:\ to your USB drive letter)

# Navigate to installation directory
cd C:\BedrockAG
```

### Step 2: Review Configuration (Optional)
Edit `appsettings.Production.json` if needed:
```powershell
notepad appsettings.Production.json
```

**Common changes:**
- `AllowedHosts`: Adjust IP ranges for your network
- `Kestrel:Endpoints`: Change ports if 5000/5001 are in use

### Step 3: Install as Windows Service
```powershell
# Run installation script (must be Administrator)
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\install-service.ps1
```

The script will:
1. Verify `BedrockAG.exe` exists
2. Check for existing service
3. Create Windows Service
4. Configure automatic startup
5. Configure restart on failure
6. Start the service

**Expected output:**
```
==================================
 Installation Complete!
==================================

Service Name:    BedrockAG
Service Status:  Running
Startup Type:    Automatic

Application URLs:
  HTTPS: https://localhost:5001
  HTTP:  http://localhost:5000
```

### Step 4: Verify Service is Running
```powershell
# Check service status
Get-Service BedrockAG

# Check if ports are listening
netstat -an | findstr "5001"
```

---

## First-Time Setup

### Step 1: Access Web Interface
1. Open web browser on server or client machine
2. Navigate to: **`https://[server-ip]:5001`**
   - Example: `https://192.168.1.100:5001`
   - Or on server: `https://localhost:5001`

**Note:** You may see a certificate warning (self-signed cert). This is normal for internal deployments.

### Step 2: Complete Setup Wizard
The application will automatically redirect to `/Setup` on first run:

1. **Create Administrator Account**
   - Email: Your admin email
   - Password: Strong password (min 8 chars, upper, lower, digit, special char)
   - First Name / Last Name

2. **System Configuration**
   - Organization name
   - Default settings

3. **Initial Site Setup** (optional)
   - Create your first site/location

### Step 3: Verify Installation
1. Log in with admin account
2. Navigate to dashboard
3. Verify all pages load correctly

---

## Service Management

### Common Commands
```powershell
# Check service status
Get-Service BedrockAG

# Start service
Start-Service BedrockAG

# Stop service
Stop-Service BedrockAG

# Restart service
Restart-Service BedrockAG

# View service properties
Get-Service BedrockAG | Format-List *
```

### Viewing Logs
**Event Viewer:**
1. Open Event Viewer (`eventvwr.msc`)
2. Navigate to: Windows Logs > Application
3. Filter by source: "BedrockAG" or ".NET Runtime"

**Application Logs** (if configured):
```powershell
# Check logs directory (if file logging is configured)
Get-ChildItem C:\BedrockAG\logs
```

### Updating the Application

**To deploy a new version:**
```powershell
# 1. Stop the service
Stop-Service BedrockAG

# 2. Backup current version
Copy-Item C:\BedrockAG\BedrockAG.exe C:\BedrockAG\BedrockAG.exe.backup
Copy-Item C:\BedrockAG\compliance_tracker.db C:\BedrockAG\compliance_tracker.db.backup

# 3. Replace executable
Copy-Item E:\deploy\BedrockAG.exe C:\BedrockAG\ -Force

# 4. Start service
Start-Service BedrockAG
```

---

## Backup and Recovery

### What to Backup
**Critical files:**
- `compliance_tracker.db` (database - ALL your data)
- `appsettings.json` (configuration)
- `appsettings.Production.json` (production config)

**Optional:**
- `logs/` directory (if configured)
- `BedrockAG.exe` (for rollback)

### Backup Procedure

**Manual Backup:**
```powershell
# Create backup directory
$backupDate = Get-Date -Format "yyyyMMdd_HHmmss"
New-Item -Path "C:\BedrockAG_Backups\$backupDate" -ItemType Directory

# Stop service (optional but recommended)
Stop-Service BedrockAG

# Copy files
Copy-Item C:\BedrockAG\compliance_tracker.db "C:\BedrockAG_Backups\$backupDate\"
Copy-Item C:\BedrockAG\appsettings*.json "C:\BedrockAG_Backups\$backupDate\"

# Restart service
Start-Service BedrockAG

Write-Host "Backup completed: C:\BedrockAG_Backups\$backupDate"
```

**Automated Backup Script:**
Save as `C:\Scripts\Backup-BedrockAG.ps1`:
```powershell
#Requires -RunAsAdministrator

$backupRoot = "C:\BedrockAG_Backups"
$backupDate = Get-Date -Format "yyyyMMdd_HHmmss"
$backupPath = Join-Path $backupRoot $backupDate

New-Item -Path $backupPath -ItemType Directory -Force | Out-Null

# Database backup
Copy-Item "C:\BedrockAG\compliance_tracker.db" $backupPath -Force

# Config backup
Copy-Item "C:\BedrockAG\appsettings*.json" $backupPath -Force

# Cleanup old backups (keep last 30 days)
Get-ChildItem $backupRoot -Directory |
    Where-Object { $_.CreationTime -lt (Get-Date).AddDays(-30) } |
    Remove-Item -Recurse -Force

Write-Host "Backup completed: $backupPath"
```

**Schedule with Task Scheduler:**
```powershell
# Create daily backup task at 2 AM
$action = New-ScheduledTaskAction -Execute "PowerShell.exe" `
    -Argument "-ExecutionPolicy Bypass -File C:\Scripts\Backup-BedrockAG.ps1"

$trigger = New-ScheduledTaskTrigger -Daily -At 2am

Register-ScheduledTask -TaskName "BedrockAG Daily Backup" `
    -Action $action `
    -Trigger $trigger `
    -User "SYSTEM" `
    -RunLevel Highest `
    -Description "Daily backup of BedrockAG database"
```

### Recovery Procedure
```powershell
# 1. Stop service
Stop-Service BedrockAG

# 2. Restore database from backup
Copy-Item "C:\BedrockAG_Backups\20251022_020000\compliance_tracker.db" `
    C:\BedrockAG\compliance_tracker.db -Force

# 3. Restore configuration (if needed)
Copy-Item "C:\BedrockAG_Backups\20251022_020000\appsettings.json" `
    C:\BedrockAG\ -Force

# 4. Start service
Start-Service BedrockAG
```

---

## Troubleshooting

### Service Won't Start

**Check Event Viewer:**
```powershell
Get-EventLog -LogName Application -Source ".NET Runtime" -Newest 10
```

**Common issues:**
1. **Port already in use (5000/5001)**
   ```powershell
   # Check what's using the port
   netstat -ano | findstr "5001"

   # Change port in appsettings.Production.json
   ```

2. **Database file locked**
   ```powershell
   # Check for other processes accessing the database
   # Restart server if needed
   ```

3. **Permission issues**
   ```powershell
   # Verify service account has access to installation directory
   icacls C:\BedrockAG
   ```

### Can't Access Web Interface

**Check firewall:**
```powershell
# Test if port is accessible
Test-NetConnection -ComputerName localhost -Port 5001

# Add firewall rule if needed
New-NetFirewallRule -DisplayName "BedrockAG HTTPS" `
    -Direction Inbound `
    -LocalPort 5001 `
    -Protocol TCP `
    -Action Allow
```

**Check service status:**
```powershell
Get-Service BedrockAG
```

### Database Errors

**"Database is locked":**
- Stop service
- Check for zombie processes: `Get-Process | Where-Object {$_.ProcessName -like "*BedrockAG*"}`
- Restart service

**"Database file not found":**
```powershell
# Verify database file exists
Test-Path C:\BedrockAG\compliance_tracker.db

# If missing, restore from backup or run initial migration
cd C:\BedrockAG
.\BedrockAG.exe -- --environment Production
# Then stop and install as service again
```

### Certificate Warnings

**Using self-signed certificate:**
- Normal for internal deployments
- Users can accept certificate warning
- Or deploy custom certificate (see below)

**Deploy custom certificate:**
1. Obtain certificate (.pfx file)
2. Update `appsettings.Production.json`:
```json
{
  "Kestrel": {
    "Endpoints": {
      "Https": {
        "Url": "https://0.0.0.0:5001",
        "Certificate": {
          "Path": "certificate.pfx",
          "Password": "your-password"
        }
      }
    }
  }
}
```

---

## Uninstallation

### Remove Service
```powershell
# Run uninstall script
cd C:\BedrockAG
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\uninstall-service.ps1
```

The script will:
1. Stop the service
2. Remove the service registration
3. **Leave files intact** (for data preservation)

### Complete Removal
```powershell
# After running uninstall script, manually delete files if desired
Remove-Item C:\BedrockAG -Recurse -Force

# Remove backups (if desired)
Remove-Item C:\BedrockAG_Backups -Recurse -Force
```

**⚠️ WARNING:** This will delete your compliance tracking database!
**Always backup `compliance_tracker.db` before complete removal!**

---

## Additional Resources

- **Security Documentation:** See [SECURITY_TODO.md](SECURITY_TODO.md)
- **Security Analysis Report:** See [SECURITY_ANALYSIS_REPORT.md](SECURITY_ANALYSIS_REPORT.md)
- **Project Repository:** (if applicable)

---

## Support Checklist

When requesting support, provide:
- [ ] Windows Server version
- [ ] Service status: `Get-Service BedrockAG`
- [ ] Recent Event Viewer errors
- [ ] `appsettings.json` (redact sensitive info)
- [ ] Steps to reproduce issue

---

## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2025-10-22 | Initial deployment guide |

---

**Document maintained by:** BedrockAG Development Team
**Last reviewed:** 2025-10-22
