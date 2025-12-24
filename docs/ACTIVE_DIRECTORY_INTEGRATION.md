# Active Directory Integration Guide

## Overview

The Cyber Team Compliance Suite fully supports Active Directory (AD) authentication for air-gapped network deployments. This allows seamless integration with your organization's existing user management infrastructure.

## Features

- **LDAP/LDAPS Authentication** - Authenticate users against Active Directory
- **Automatic User Provisioning** - Create local accounts automatically on first AD login
- **Group-Based Role Mapping** - Map AD groups to application roles
- **User Sync** - Keep user details synchronized with AD
- **Fallback Authentication** - Optional local authentication when AD is unavailable
- **Service Account or Computer Account** - Flexible authentication options
- **Air-Gapped Network Support** - Works in isolated networks

## Prerequisites

### Active Directory Requirements

1. **Domain Controller Access**
   - Network connectivity to at least one Domain Controller
   - Port 389 (LDAP) or 636 (LDAPS) accessible
   - Port 3268 (Global Catalog) for multi-domain environments (optional)

2. **Service Account (Optional but Recommended)**
   - Create a service account for the application to query AD
   - Requires "Read" permissions on user and group objects
   - Does NOT require administrative privileges
   - Example: `svc_compliance_app`

3. **AD Group Structure**
   - Create AD groups for different application roles:
     - Example: `Compliance-Administrators`
     - Example: `Compliance-Users`
     - Example: `Compliance-Auditors`

### Server Requirements

1. **Operating System**
   - Windows Server 2016 or later
   - Domain-joined server (recommended) OR network access to DC

2. **Application Installation**
   - Compliance Suite installed as Windows Service
   - .NET 9.0 Runtime (included in self-contained deployment)

## Configuration

### Step 1: Edit appsettings.Production.json

The configuration file is located in the application directory. Edit the `ActiveDirectory` section:

```json
{
  "ActiveDirectory": {
    "Enabled": true,
    "LdapServer": "dc01.contoso.local",
    "LdapPort": 636,
    "UseSsl": true,
    "Domain": "CONTOSO",
    "BaseDN": "DC=contoso,DC=local",
    "ServiceAccountUsername": "svc_compliance_app@contoso.local",
    "ServiceAccountPassword": "YourSecurePassword",
    "UserSearchFilter": "(&(objectClass=user)(sAMAccountName={0}))",
    "GroupSearchFilter": "(&(objectClass=group)(cn={0}))",
    "AutoProvisionUsers": true,
    "SyncUserDetailsOnLogin": true,
    "AllowLocalFallback": true,
    "TimeoutSeconds": 30,
    "GroupRoleMappings": {
      "Compliance-Administrators": "Administrator",
      "Compliance-Users": "User",
      "Security-Officers": "Administrator",
      "Domain Admins": "Administrator"
    },
    "DefaultRole": "User",
    "AllowedGroups": []
  }
}
```

### Configuration Options Explained

#### Basic Settings

| Setting | Description | Example |
|---------|-------------|---------|
| `Enabled` | Enable/disable AD authentication | `true` |
| `LdapServer` | Domain Controller hostname or IP | `dc01.contoso.local` or `10.0.1.10` |
| `LdapPort` | LDAP port (389=LDAP, 636=LDAPS) | `636` |
| `UseSsl` | Use encrypted LDAPS connection | `true` (recommended) |
| `Domain` | NetBIOS or DNS domain name | `CONTOSO` or `contoso.local` |
| `BaseDN` | LDAP search base Distinguished Name | `DC=contoso,DC=local` |

#### Service Account Settings

| Setting | Description | Example |
|---------|-------------|---------|
| `ServiceAccountUsername` | Account for LDAP queries (leave empty for computer account) | `svc_compliance_app@contoso.local` |
| `ServiceAccountPassword` | Password for service account | `YourSecurePassword` |

**Note:** If both `ServiceAccountUsername` and `ServiceAccountPassword` are empty, the application will use the computer account (server must be domain-joined).

#### Search Filters

| Setting | Description | Default |
|---------|-------------|---------|
| `UserSearchFilter` | LDAP filter to find users ({0} = username) | `(&(objectClass=user)(sAMAccountName={0}))` |
| `GroupSearchFilter` | LDAP filter to find groups ({0} = group name) | `(&(objectClass=group)(cn={0}))` |

#### User Provisioning

| Setting | Description | Recommended |
|---------|-------------|-------------|
| `AutoProvisionUsers` | Create local accounts for AD users on first login | `true` |
| `SyncUserDetailsOnLogin` | Update user details from AD on each login | `true` |
| `AllowLocalFallback` | Allow local authentication if AD fails | `true` |

#### Group and Role Mapping

| Setting | Description | Example |
|---------|-------------|---------|
| `GroupRoleMappings` | Map AD groups to application roles | `{"Domain Admins": "Administrator"}` |
| `DefaultRole` | Role for users not in mapped groups | `User` |
| `AllowedGroups` | Restrict login to specific AD groups (empty = all users) | `["Compliance-Users", "Compliance-Admins"]` |

### Step 2: Configure SSL/TLS (LDAPS)

For production environments, **ALWAYS use LDAPS (port 636)** to encrypt credentials in transit.

#### Enable LDAPS on Domain Controller

1. Install a certificate on your Domain Controller:
   - Use your internal PKI/CA to issue a certificate
   - Certificate must have the DC's FQDN in Subject/SAN
   - Place in `Local Computer > Personal > Certificates`

2. Verify LDAPS is working:
   ```powershell
   Test-NetConnection dc01.contoso.local -Port 636
   ```

3. For air-gapped environments with self-signed certificates:
   - The application accepts self-signed certificates by default
   - For production, use your organization's internal CA

### Step 3: Create Service Account

On your Domain Controller, create a service account:

```powershell
# Create service account
New-ADUser -Name "Compliance App Service" `
           -SamAccountName "svc_compliance_app" `
           -UserPrincipalName "svc_compliance_app@contoso.local" `
           -Description "Service account for Compliance Suite AD authentication" `
           -PasswordNeverExpires $true `
           -AccountPassword (ConvertTo-SecureString "YourSecurePassword" -AsPlainText -Force) `
           -Enabled $true

# Grant read permissions to the Users and Groups containers (if not inherited)
# This is typically inherited by default - no special permissions needed
```

**Security Note:** The service account only needs READ permissions. Do NOT grant administrative privileges.

### Step 4: Create AD Groups for Role Mapping

```powershell
# Create application-specific AD groups
New-ADGroup -Name "Compliance-Administrators" `
            -GroupScope Global `
            -GroupCategory Security `
            -Description "Compliance Suite Administrators"

New-ADGroup -Name "Compliance-Users" `
            -GroupScope Global `
            -GroupCategory Security `
            -Description "Compliance Suite Users"

# Add users to groups
Add-ADGroupMember -Identity "Compliance-Administrators" -Members "john.doe", "jane.smith"
Add-ADGroupMember -Identity "Compliance-Users" -Members "user1", "user2"
```

### Step 5: Apply Database Migration

After updating the configuration, apply the database migration:

```powershell
# If running as a service, stop it first
Stop-Service "Cyber Team Compliance Suite"

# Apply the migration
cd "C:\Program Files\Cyber Team Compliance Suite"
.\BedrockAG.exe

# The application will automatically apply pending migrations on startup

# If running as a service, start it
Start-Service "Cyber Team Compliance Suite"
```

### Step 6: Test AD Connection

1. Start the application
2. Check the application logs for AD connection status:
   ```
   [Information] Successfully connected to Active Directory
   ```

3. Test login with an AD account:
   - Navigate to https://your-server:5001
   - Login with: `username` (just the sAMAccountName, not DOMAIN\username)
   - Password: Your AD password

## User Login Formats

Users can login using their **username only** (sAMAccountName):

- ✅ **Correct**: `john.doe`
- ❌ **Incorrect**: `CONTOSO\john.doe`
- ❌ **Incorrect**: `john.doe@contoso.local`

The application will automatically append the domain for authentication.

## How It Works

### Authentication Flow

1. **User enters credentials** on the login page
2. **AD Authentication Attempt** (if enabled):
   - Application connects to Domain Controller via LDAP/LDAPS
   - Validates username and password against AD
   - Retrieves user details (name, email, groups)
   - Checks group membership against `AllowedGroups` (if configured)
3. **User Provisioning** (if `AutoProvisionUsers` is enabled):
   - Creates local user account if it doesn't exist
   - Maps AD groups to application roles based on `GroupRoleMappings`
   - Stores user details in local database
4. **User Sync** (if `SyncUserDetailsOnLogin` is enabled):
   - Updates existing user's name, email, and role from AD
   - Marks last sync timestamp
5. **Fallback** (if AD fails and `AllowLocalFallback` is enabled):
   - Attempts local authentication with local password
   - Only works for users with local passwords set

### Group-to-Role Mapping

The application maps AD groups to application roles:

1. Retrieves all groups the user is a member of (including nested groups)
2. Checks groups against `GroupRoleMappings` in order
3. Assigns the first matching role
4. If no matches, assigns `DefaultRole`

**Example:**
```json
"GroupRoleMappings": {
  "Domain Admins": "Administrator",
  "Compliance-Administrators": "Administrator",
  "Compliance-Users": "User"
}
```

- User in "Domain Admins" → `Administrator` role
- User in "Compliance-Users" → `User` role
- User in no mapped groups → `DefaultRole` (usually "User")

## Troubleshooting

### Problem: "Active Directory server is not available"

**Causes:**
- Domain Controller is offline
- Network connectivity issues
- Firewall blocking LDAP/LDAPS port
- Incorrect `LdapServer` setting

**Solutions:**
1. Verify DC connectivity:
   ```powershell
   Test-NetConnection dc01.contoso.local -Port 636
   ```
2. Check firewall rules
3. Verify `LdapServer` and `LdapPort` settings
4. Check application logs for detailed error messages

### Problem: "Invalid username or password" for valid AD credentials

**Causes:**
- User account is disabled in AD
- User account is locked out
- Incorrect `Domain` or `BaseDN` setting
- Service account doesn't have read permissions

**Solutions:**
1. Verify user account status in AD:
   ```powershell
   Get-ADUser -Identity john.doe | Select-Object Enabled, LockedOut
   ```
2. Verify `Domain` and `BaseDN` settings match your AD structure
3. Test service account credentials manually:
   ```powershell
   Test-ADAuthentication -Username "svc_compliance_app" -Password "YourPassword"
   ```

### Problem: "User is not authorized to access this application"

**Cause:**
- User is not in any of the `AllowedGroups`

**Solution:**
1. Check user's group membership:
   ```powershell
   Get-ADUser -Identity john.doe -Properties MemberOf | Select-Object -ExpandProperty MemberOf
   ```
2. Add user to an allowed group, or update `AllowedGroups` in configuration

### Problem: SSL/TLS certificate errors with LDAPS

**Causes:**
- Domain Controller doesn't have a valid certificate
- Certificate is self-signed and not trusted
- Certificate Subject doesn't match DC hostname

**Solutions:**
1. Install proper certificate on DC from your internal CA
2. For testing with self-signed certificates, the app already accepts them
3. Verify certificate:
   ```powershell
   Get-ChildItem -Path Cert:\LocalMachine\My | Where-Object {$_.Subject -like "*dc01*"}
   ```

### Problem: Users get wrong role/permissions

**Cause:**
- `GroupRoleMappings` not configured correctly
- User not in expected AD groups

**Solutions:**
1. Check user's AD group membership
2. Verify `GroupRoleMappings` configuration
3. Check application logs for role assignment:
   ```
   [Information] Auto-provisioned Active Directory user 'john.doe' with role 'User'
   ```

## Security Best Practices

### 1. Use LDAPS (SSL/TLS)
Always use LDAPS (port 636) in production to encrypt credentials in transit.

```json
"LdapPort": 636,
"UseSsl": true
```

### 2. Use a Dedicated Service Account
Create a dedicated service account with minimal permissions (read-only).

### 3. Restrict Access with AllowedGroups
Limit application access to specific AD groups:

```json
"AllowedGroups": ["Compliance-Users", "Compliance-Administrators"]
```

### 4. Secure Configuration Files
Protect `appsettings.Production.json` with file system permissions:

```powershell
# Restrict access to Administrators and SYSTEM only
icacls "C:\Program Files\Cyber Team Compliance Suite\appsettings.Production.json" /inheritance:r
icacls "C:\Program Files\Cyber Team Compliance Suite\appsettings.Production.json" /grant:r "Administrators:F"
icacls "C:\Program Files\Cyber Team Compliance Suite\appsettings.Production.json" /grant:r "SYSTEM:F"
```

### 5. Use Strong Service Account Password
Follow your organization's password policy for the service account.

### 6. Enable Audit Logging
Monitor authentication events in application logs and Windows Event Viewer.

### 7. Regular Security Reviews
- Review `GroupRoleMappings` regularly
- Audit service account permissions
- Monitor failed login attempts
- Review `AllowedGroups` membership

## Advanced Scenarios

### Multi-Domain Environments

For multiple domain forests, use Global Catalog:

```json
"LdapServer": "gc.contoso.local",
"LdapPort": 3268,
"BaseDN": "DC=contoso,DC=local"
```

### Read-Only Domain Controllers (RODC)

The application works with RODCs as it only performs read operations and authentication.

### High Availability

Configure multiple domain controllers by using a DNS round-robin name:

```json
"LdapServer": "domain.contoso.local"
```

The DNS record should point to multiple DCs.

### Non-Domain-Joined Server

If the server is not domain-joined, you **must** specify a service account:

```json
"ServiceAccountUsername": "svc_compliance_app@contoso.local",
"ServiceAccountPassword": "YourSecurePassword"
```

### Custom LDAP Filters

For organizations with specific user structures:

```json
"UserSearchFilter": "(&(objectClass=user)(sAMAccountName={0})(department=Security))"
```

This example only allows users from the "Security" department.

## Migration from Local to AD Authentication

### Existing Installations

1. **Plan the migration**:
   - Map existing local users to AD accounts
   - Decide on role mapping strategy

2. **Enable AD with fallback**:
   ```json
   "Enabled": true,
   "AllowLocalFallback": true
   ```

3. **Test with AD users**:
   - Verify AD users can login
   - Verify role mappings are correct

4. **Optional: Disable local fallback** after testing:
   ```json
   "AllowLocalFallback": false
   ```

### Matching Local and AD Accounts

The application matches AD users to existing local accounts by:
1. Email address (if AD email matches local email)
2. Username (if AD sAMAccountName matches local username)

Existing local accounts will be automatically linked to AD accounts on first AD login.

## Support

For issues or questions:
- Check application logs: `C:\Program Files\Cyber Team Compliance Suite\logs\`
- Review Windows Event Viewer for authentication events
- Contact your system administrator

## Appendix: Configuration Examples

### Example 1: Basic Configuration (Domain-Joined Server)

```json
{
  "ActiveDirectory": {
    "Enabled": true,
    "LdapServer": "dc01.internal.local",
    "LdapPort": 636,
    "UseSsl": true,
    "Domain": "INTERNAL",
    "BaseDN": "DC=internal,DC=local",
    "ServiceAccountUsername": "",
    "ServiceAccountPassword": "",
    "AutoProvisionUsers": true,
    "GroupRoleMappings": {
      "Domain Admins": "Administrator"
    },
    "DefaultRole": "User"
  }
}
```

### Example 2: Restricted Access Configuration

```json
{
  "ActiveDirectory": {
    "Enabled": true,
    "LdapServer": "dc01.secure.mil",
    "LdapPort": 636,
    "UseSsl": true,
    "Domain": "SECURE",
    "BaseDN": "DC=secure,DC=mil",
    "ServiceAccountUsername": "svc_compliance@secure.mil",
    "ServiceAccountPassword": "ComplexPassword123!",
    "AutoProvisionUsers": false,
    "AllowLocalFallback": false,
    "GroupRoleMappings": {
      "Cyber-Team-Admins": "Administrator",
      "Cyber-Team-Users": "User"
    },
    "AllowedGroups": ["Cyber-Team-Admins", "Cyber-Team-Users"],
    "DefaultRole": "User"
  }
}
```

### Example 3: Air-Gapped Network with LDAP (Testing Only)

**WARNING:** This is for isolated testing environments only. Production should use LDAPS.

```json
{
  "ActiveDirectory": {
    "Enabled": true,
    "LdapServer": "10.0.1.10",
    "LdapPort": 389,
    "UseSsl": false,
    "Domain": "AIRGAP",
    "BaseDN": "DC=airgap,DC=local",
    "ServiceAccountUsername": "svc_app",
    "ServiceAccountPassword": "Password123",
    "AutoProvisionUsers": true,
    "AllowLocalFallback": true,
    "DefaultRole": "User"
  }
}
```
