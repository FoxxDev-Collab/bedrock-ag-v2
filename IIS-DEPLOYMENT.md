# BedrockAG - IIS Deployment Guide

## Overview

BedrockAG is deployed as a **self-contained** .NET application, meaning:
- ✅ No .NET runtime installation required on the server
- ✅ All dependencies are included in the deployment package
- ✅ Simplified deployment to air-gapped environments
- ✅ No version conflicts with other .NET applications

## Prerequisites

**Windows Server Requirements:**
- Windows Server 2016 or later (or Windows 10/11 with IIS)
- IIS (Internet Information Services) installed
- Administrator access

**Optional but Recommended:**
- ASP.NET Core Module V2 (improves compatibility but not strictly required)
  - Download: [.NET 8 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/8.0)

## Quick Installation (Recommended)

### Step 1: Extract Files

Extract the deployment package to your desired location:
```
C:\inetpub\wwwroot\BedrockAG
```

### Step 2: Run Installation Script

1. Navigate to the installation directory in Windows Explorer:
   ```
   C:\inetpub\wwwroot\BedrockAG
   ```
2. Right-click on **install.cmd** and select **"Run as administrator"**

### Step 3: Access Application

Open a browser and navigate to:
```
http://localhost
```

**Done!** The installation script handles:
- Creating IIS application pool (no managed code)
- Setting proper permissions for the app pool identity
- Creating the IIS website
- Starting all services

### Custom Installation

To customize the installation, edit the variables at the top of **install.cmd** before running:

```batch
set SITE_NAME=BedrockAG
set APP_POOL_NAME=BedrockAG
set PORT=80
set HOST_NAME=
```

## Manual Installation

If you prefer to install manually:

### Step 1: Install IIS

If IIS is not installed, run PowerShell as Administrator:

```powershell
Enable-WindowsOptionalFeature -Online -FeatureName IIS-WebServerRole
```

### Step 2: Create Application Pool

1. Open **IIS Manager** (`inetmgr`)
2. Right-click **Application Pools** → **Add Application Pool**
   - Name: `BedrockAG`
   - .NET CLR version: **No Managed Code** (important for self-contained apps!)
   - Managed pipeline mode: **Integrated**
3. Click **OK**
4. Select the new app pool → **Advanced Settings**
   - Set **Start Mode**: `AlwaysRunning`
   - Set **Idle Time-out**: `0` (disabled)

### Step 3: Set Permissions

Run PowerShell as Administrator:

```powershell
$appPath = "C:\inetpub\wwwroot\BedrockAG"
$appPoolIdentity = "IIS AppPool\BedrockAG"

# Grant full control for database and log files
icacls $appPath /grant "${appPoolIdentity}:(OI)(CI)F" /T

# Create logs directory
New-Item -ItemType Directory -Path "$appPath\logs" -Force
```

### Step 4: Create Website

1. In **IIS Manager**, right-click **Sites** → **Add Website**
   - Site name: `BedrockAG`
   - Application pool: `BedrockAG`
   - Physical path: `C:\inetpub\wwwroot\BedrockAG`
   - Binding:
     - Type: `http`
     - Port: `80` (or your preferred port)
     - Host name: (leave blank or enter domain name)
2. Click **OK**

### Step 5: Start the Site

1. In IIS Manager, select the **BedrockAG** site
2. Click **Start** in the Actions pane

## Verification

1. Open a browser and navigate to: `http://localhost` (or your configured URL)
2. You should see the BedrockAG login/setup page
3. Complete the initial setup wizard

## Configuration

### Database Location

By default, the SQLite database is created as `bedrock.db` in the application folder.

To change the location, edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "DataSource=C:\\Data\\bedrock.db;Password=your-encryption-key"
  }
}
```

**Important:** Ensure the app pool identity has write access to the database location.

### Active Directory Configuration

Edit `appsettings.json` to configure AD integration:

```json
{
  "ActiveDirectory": {
    "Domain": "company.local",
    "LdapPath": "LDAP://DC=company,DC=local",
    "Username": "ad-service-account",
    "Password": "encrypted-password"
  }
}
```

### Environment Settings

The `web.config` sets the environment to `Production` by default. To change:

```xml
<environmentVariables>
  <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Development" />
</environmentVariables>
```

## Troubleshooting

### Enable Detailed Logging

If the site doesn't work, enable stdout logging:

1. Edit `web.config` in the application folder
2. Change `stdoutLogEnabled="false"` to `stdoutLogEnabled="true"`
3. Restart the application pool in IIS Manager
4. Reproduce the error
5. Check logs in the `logs` folder

### Common Issues

#### HTTP Error 500.30 - ANCM In-Process Start Failure

**Cause:** App pool doesn't have write permissions

**Fix:**
```powershell
icacls "C:\inetpub\wwwroot\BedrockAG" /grant "IIS AppPool\BedrockAG:(OI)(CI)F" /T
```

#### HTTP Error 500.19 - Configuration Error

**Cause:** web.config is missing or corrupt

**Fix:** Ensure `web.config` exists in the application root directory

#### Database Errors on Startup

**Cause:** App pool identity can't write to database location

**Fix:** Grant write permissions to the database folder:
```powershell
icacls "C:\inetpub\wwwroot\BedrockAG" /grant "IIS AppPool\BedrockAG:(OI)(CI)F" /T
```

#### Application Won't Start

**Symptoms:** 502.5 or 500.0 errors

**Fix:** Check Windows Event Viewer:
1. Open **Event Viewer**
2. Navigate to: **Windows Logs** → **Application**
3. Look for errors from **IIS AspNetCore Module V2**

### View Event Logs

Check detailed error information:

```powershell
# View last 10 application errors
Get-EventLog -LogName Application -EntryType Error -Newest 10 |
  Where-Object {$_.Source -like "*IIS*"} |
  Format-List
```

## Security Hardening

### 1. Use HTTPS

Configure SSL certificate in IIS:

1. Obtain an SSL certificate
2. In IIS Manager, select the site → **Bindings** → **Add**
3. Type: `https`, Port: `443`, SSL Certificate: (select certificate)
4. Update `web.config` to enforce HTTPS (already configured)

### 2. Restrict App Pool Identity

Instead of ApplicationPoolIdentity, use a dedicated service account:

1. Create a dedicated Windows service account
2. Grant it only necessary permissions
3. Configure in IIS Manager → App Pool → Advanced Settings → Identity

### 3. Enable FIPS Mode (STIG Compliance)

For full STIG compliance, enable FIPS 140-2 mode:

```powershell
# Enable FIPS mode (requires reboot)
Set-ItemProperty -Path "HKLM:\System\CurrentControlSet\Control\Lsa\FipsAlgorithmPolicy" -Name "Enabled" -Value 1
```

Then restart the server.

### 4. Restrict Database Permissions

Ensure the database file has minimal permissions:

```powershell
$dbPath = "C:\inetpub\wwwroot\BedrockAG\bedrock.db"
icacls $dbPath /inheritance:r
icacls $dbPath /grant "IIS AppPool\BedrockAG:(R,W)"
icacls $dbPath /grant "Administrators:(F)"
```

## Updating the Application

### Step 1: Backup

```powershell
# Stop the app pool
Stop-WebAppPool -Name "BedrockAG"

# Backup database
Copy-Item "C:\inetpub\wwwroot\BedrockAG\bedrock.db" `
          -Destination "C:\Backups\bedrock.db.$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"

# Backup configuration
Copy-Item "C:\inetpub\wwwroot\BedrockAG\appsettings.json" `
          -Destination "C:\Backups\appsettings.json.bak"
```

### Step 2: Update Files

1. Extract new version to a temporary folder
2. Replace application files (except `bedrock.db`, `appsettings.json`, `web.config`)
3. Or use xcopy:
   ```cmd
   xcopy "C:\Temp\BedrockAG-New\*" "C:\inetpub\wwwroot\BedrockAG" /E /Y /EXCLUDE:exclude.txt
   ```

### Step 3: Restart

```powershell
Start-WebAppPool -Name "BedrockAG"
```

## Uninstallation

### Quick Uninstall

Right-click on **uninstall.cmd** and select **"Run as administrator"**

This will:
- Backup the database to your Desktop
- Remove IIS website and application pool
- Preserve application files

### Manual Uninstall

```powershell
# Remove website
Remove-Website -Name "BedrockAG"

# Remove application pool
Remove-WebAppPool -Name "BedrockAG"

# Remove files (if desired)
Remove-Item -Path "C:\inetpub\wwwroot\BedrockAG" -Recurse -Force
```

## Performance Tuning

### Optimize App Pool

```powershell
# Increase worker process count for multi-core servers
Set-ItemProperty "IIS:\AppPools\BedrockAG" -Name "processModel.maxProcesses" -Value 4

# Adjust request queue limit
Set-ItemProperty "IIS:\AppPools\BedrockAG" -Name "queueLength" -Value 2000
```

### Enable Compression

IIS compression is enabled by default in the application. To verify:

1. IIS Manager → Server node → Compression
2. Ensure both static and dynamic compression are enabled

## Support and Documentation

- Application logs: `C:\inetpub\wwwroot\BedrockAG\logs`
- Windows Event Logs: Event Viewer → Application
- IIS Logs: `C:\inetpub\logs\LogFiles`

For additional support, refer to the main application documentation.

## Deployment Checklist

- [ ] IIS is installed and running
- [ ] Files extracted to installation directory
- [ ] Installation script run successfully
- [ ] Website accessible via browser
- [ ] Initial setup wizard completed
- [ ] Active Directory configured (if applicable)
- [ ] SSL certificate installed (for production)
- [ ] Database backup scheduled
- [ ] Firewall rules configured (if needed)
- [ ] FIPS mode enabled (for STIG compliance)
