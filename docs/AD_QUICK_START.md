# Active Directory Integration - Quick Start Guide

## 5-Minute Setup for Air-Gapped Networks

This quick start guide will get you up and running with Active Directory authentication in minutes.

## Configuration Methods

You can configure Active Directory in **two ways**:

### Method 1: Admin Web Interface (Recommended)
Configure AD directly through the application's web interface - no file editing required!

### Method 2: Manual Configuration File Editing
Edit the configuration file directly for automated deployments or when web interface is not available.

## Prerequisites Checklist

- [ ] Windows Server with network access to Domain Controller
- [ ] Domain Controller hostname/IP (e.g., `dc01.yourdomain.local`)
- [ ] Domain name (e.g., `YOURDOMAIN`)
- [ ] Service account credentials (optional but recommended)
- [ ] AD groups created for users (optional)

---

# Method 1: Admin Web Interface (Recommended)

## Step 1: Login as Administrator

1. Navigate to the application: `https://your-server:5001`
2. Login with an administrator account
3. Go to **Administration → Active Directory** in the navigation menu

## Step 2: Configure Settings

Fill in the form with your AD details:

**Basic Settings:**
- ✅ Enable Active Directory
- LDAP Server: `dc01.yourdomain.local`
- LDAP Port: `636` (LDAPS) or `389` (LDAP)
- ✅ Use SSL/TLS
- Domain: `YOURDOMAIN`
- Base DN: `DC=yourdomain,DC=local`

**Service Account (if needed):**
- Leave empty for domain-joined servers
- Fill in for non-domain-joined servers

## Step 3: Test Connection

Click **"Test Connection"** to verify settings before saving.

## Step 4: Save and Restart

1. Click **"Save Configuration"**
2. Restart the application service:
   ```powershell
   Restart-Service "Cyber Team Compliance Suite"
   ```

## Step 5: Test Login

Login with an AD account (username only, no DOMAIN\ prefix).

**Done!** Users can now login with their Active Directory credentials.

---

# Method 2: Manual Configuration File Editing

## Step 1: Stop the Service

```powershell
Stop-Service "Cyber Team Compliance Suite" -ErrorAction SilentlyContinue
```

## Step 2: Edit Configuration

Open the configuration file in the application directory:

```powershell
cd "C:\Program Files\Cyber Team Compliance Suite"
notepad appsettings.Production.json
```

### Minimal Configuration (Domain-Joined Server)

Replace the `ActiveDirectory` section with:

```json
"ActiveDirectory": {
  "Enabled": true,
  "LdapServer": "dc01.yourdomain.local",
  "LdapPort": 636,
  "UseSsl": true,
  "Domain": "YOURDOMAIN",
  "BaseDN": "DC=yourdomain,DC=local",
  "AutoProvisionUsers": true,
  "AllowLocalFallback": true,
  "DefaultRole": "User"
}
```

**Replace:**
- `dc01.yourdomain.local` → Your DC hostname
- `YOURDOMAIN` → Your domain NetBIOS name
- `DC=yourdomain,DC=local` → Your LDAP base DN

### With Service Account (Non-Domain-Joined or Extra Security)

Add these two lines inside the `ActiveDirectory` section:

```json
"ServiceAccountUsername": "svc_compliance_app@yourdomain.local",
"ServiceAccountPassword": "YourSecurePassword",
```

### With Role Mapping (Recommended)

Add this inside the `ActiveDirectory` section:

```json
"GroupRoleMappings": {
  "Domain Admins": "Administrator",
  "Compliance-Administrators": "Administrator",
  "IT-Staff": "User"
},
```

## Step 3: Apply Database Changes

The application will automatically apply database changes on first startup. Just start the service:

```powershell
Start-Service "Cyber Team Compliance Suite"
```

## Step 4: Test Login

1. Open browser: `https://your-server:5001`
2. Login with AD credentials:
   - **Username**: `john.doe` (just the username, not DOMAIN\username)
   - **Password**: Your AD password
3. User account will be automatically created on first login

## Step 5: Verify (Optional)

Check the application logs to confirm AD connection:

```powershell
Get-Content "C:\Program Files\Cyber Team Compliance Suite\logs\app-*.log" -Tail 50
```

Look for:
```
[Information] User 'john.doe' logged in via Active Directory
[Information] Auto-provisioned Active Directory user 'john.doe' with role 'User'
```

## Common Configuration Patterns

### Pattern 1: Open Access (All AD Users)

```json
{
  "Enabled": true,
  "LdapServer": "dc.contoso.local",
  "Domain": "CONTOSO",
  "BaseDN": "DC=contoso,DC=local",
  "AutoProvisionUsers": true,
  "AllowLocalFallback": true,
  "AllowedGroups": []
}
```

### Pattern 2: Restricted Access (Specific Groups Only)

```json
{
  "Enabled": true,
  "LdapServer": "dc.secure.mil",
  "Domain": "SECURE",
  "BaseDN": "DC=secure,DC=mil",
  "AutoProvisionUsers": true,
  "AllowedGroups": ["Compliance-Users", "Compliance-Admins"]
}
```

### Pattern 3: AD Only (No Local Fallback)

```json
{
  "Enabled": true,
  "LdapServer": "dc.company.local",
  "Domain": "COMPANY",
  "BaseDN": "DC=company,DC=local",
  "AutoProvisionUsers": true,
  "AllowLocalFallback": false
}
```

## Troubleshooting

### "Active Directory server is not available"

**Quick Fix:**
1. Verify DC is reachable:
   ```powershell
   Test-NetConnection dc01.yourdomain.local -Port 636
   ```
2. Check domain name is correct
3. Try port 389 if LDAPS (636) is not configured

### "Invalid username or password" (but credentials are correct)

**Quick Fix:**
1. Verify `Domain` and `BaseDN` settings
2. Check user account is not disabled/locked in AD:
   ```powershell
   Get-ADUser -Identity john.doe | Select Enabled, LockedOut
   ```

### Can't login after enabling AD

**Quick Fix:**
1. Temporarily enable fallback:
   ```json
   "AllowLocalFallback": true
   ```
2. Restart service and login with local admin account
3. Check logs for specific error

## Next Steps

1. **Set up role mapping** - Map AD groups to Administrator/User roles
2. **Create AD groups** - Create security groups for better access control
3. **Test with multiple users** - Verify auto-provisioning works
4. **Review security** - See full documentation for security best practices

## Full Documentation

For detailed configuration options, troubleshooting, and advanced scenarios, see:
- [docs/ACTIVE_DIRECTORY_INTEGRATION.md](ACTIVE_DIRECTORY_INTEGRATION.md)
- [docs/AD_CONFIGURATION_TEMPLATE.json](AD_CONFIGURATION_TEMPLATE.json)

## Support

**Logs Location:** `C:\Program Files\Cyber Team Compliance Suite\logs\`

**Configuration File:** `C:\Program Files\Cyber Team Compliance Suite\appsettings.Production.json`

**Service Control:**
```powershell
# Check service status
Get-Service "Cyber Team Compliance Suite"

# View service logs
Get-EventLog -LogName Application -Source "Cyber Team Compliance Suite" -Newest 20

# Restart service
Restart-Service "Cyber Team Compliance Suite"
```
