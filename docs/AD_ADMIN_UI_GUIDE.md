# Active Directory Admin Configuration Interface

## Overview

The Cyber Team Compliance Suite includes a web-based administration interface for configuring Active Directory authentication. Administrators can configure AD settings, test connections, and manage authentication without needing to manually edit configuration files.

## Accessing the Admin Interface

### Requirements
- **Administrator Role** - You must be logged in as an Administrator
- **Network Access** - Server must have network connectivity to Domain Controllers (for testing)

### Navigation
1. Login to the application
2. Navigate to **Administration → Active Directory** in the main navigation menu
3. The AD configuration page will display current settings

## Configuration Interface

### Page Sections

#### 1. Basic Settings
Configure the core AD connection parameters:

| Field | Description | Example |
|-------|-------------|---------|
| **Enable Active Directory** | Turn AD authentication on/off | ✓ Checked |
| **LDAP Server** | Domain Controller hostname or IP | `dc01.contoso.local` |
| **LDAP Port** | LDAP (389) or LDAPS (636) | `636` |
| **Use SSL/TLS** | Encrypt LDAP traffic (recommended) | ✓ Checked |
| **Domain** | NetBIOS or DNS domain name | `CONTOSO` |
| **Base DN** | LDAP search base | `DC=contoso,DC=local` |

#### 2. Service Account (Optional)
Configure credentials for LDAP queries:

| Field | Description |
|-------|-------------|
| **Service Account Username** | Account for binding to LDAP (leave empty for computer account) |
| **Service Account Password** | Password for service account |
| **Confirm Password** | Re-enter password for verification |

**Note:** Leave empty if the server is domain-joined and you want to use the computer account.

#### 3. User Provisioning
Control how AD users are managed:

| Setting | Description | Recommended |
|---------|-------------|-------------|
| **Auto-Provision Users** | Create local accounts automatically on first login | ✓ Enabled |
| **Sync User Details on Login** | Update name/email from AD each login | ✓ Enabled |
| **Allow Local Fallback** | Allow local auth if AD unavailable | ✓ Enabled |
| **Timeout (seconds)** | LDAP operation timeout | 30 |
| **Default Role** | Role for users not in mapped groups | User |

#### 4. Group & Access Control
Configure group-to-role mappings and access restrictions:

**Group Role Mappings (JSON):**
```json
{
  "Domain Admins": "Administrator",
  "Compliance-Administrators": "Administrator",
  "Security-Officers": "Administrator",
  "Compliance-Users": "User",
  "IT-Staff": "User"
}
```

**Allowed Groups (comma-separated):**
```
Compliance-Users, Compliance-Administrators, Security-Officers
```
Leave empty to allow all authenticated AD users.

#### 5. Advanced Settings
Customize LDAP search filters:

| Field | Default | Description |
|-------|---------|-------------|
| **User Search Filter** | `(&(objectClass=user)(sAMAccountName={0}))` | LDAP filter to find users |
| **Group Search Filter** | `(&(objectClass=group)(cn={0}))` | LDAP filter to find groups |

## Using the Interface

### Initial Configuration

1. **Access the page** via Administration → Active Directory
2. **Check "Enable Active Directory"**
3. **Fill in Basic Settings:**
   - LDAP Server (your DC hostname)
   - LDAP Port (636 for LDAPS)
   - Check "Use SSL/TLS"
   - Domain name
   - Base DN
4. **Configure Service Account** (if needed)
5. **Click "Test Connection"** to verify settings
6. **Review User Provisioning** settings
7. **Configure Group Role Mappings** (optional but recommended)
8. **Click "Save Configuration"**
9. **Restart the service** for changes to take effect

### Testing the Configuration

Before saving, use the **"Test Connection"** button to verify:
- Network connectivity to Domain Controller
- LDAP/LDAPS port accessibility
- Service account credentials (if configured)
- Base DN validity

**Success Message:**
```
Successfully connected to Active Directory
```

**Failure Messages:**
```
Active Directory server is not available
Connection failed: [specific error]
```

### Saving Configuration

When you click **"Save Configuration"**:

1. Settings are validated
2. Configuration is written to both:
   - `appsettings.Production.json`
   - `appsettings.json` (for development)
3. Success message displayed
4. **Important:** Application must be restarted for changes to take effect

### Applying Changes

After saving, restart the service:

```powershell
Restart-Service "Cyber Team Compliance Suite"
```

Or if running in console mode, stop and restart the application.

## Configuration Persistence

### Where Settings Are Stored

Settings are saved to JSON configuration files:
- **Production:** `appsettings.Production.json`
- **Development:** `appsettings.json`

### Security Considerations

**Protect configuration files containing passwords:**

```powershell
# Restrict access to configuration files
icacls "appsettings.Production.json" /inheritance:r
icacls "appsettings.Production.json" /grant:r "Administrators:F"
icacls "appsettings.Production.json" /grant:r "SYSTEM:F"
```

### Backup Configuration

Before making changes, backup your configuration:

```powershell
Copy-Item "appsettings.Production.json" "appsettings.Production.json.backup"
```

## Help System

### Built-in Help
Click the **"Help"** button on the configuration page to access:
- Quick Start Guide
- Detailed field descriptions
- Service account setup instructions
- Group mapping examples
- Troubleshooting tips
- Security best practices

### Help Topics Include:
- Basic Settings explanations
- Service Account creation
- User Provisioning options
- Group & Access Control
- Advanced LDAP filters
- Common troubleshooting scenarios
- Security recommendations

## Common Workflows

### Scenario 1: First-Time Setup (Domain-Joined Server)

1. Navigate to Administration → Active Directory
2. Enable Active Directory ✓
3. Enter:
   - LDAP Server: `dc.company.local`
   - Port: `636`
   - Use SSL: ✓
   - Domain: `COMPANY`
   - Base DN: `DC=company,DC=local`
4. Test Connection
5. Save Configuration
6. Restart service

### Scenario 2: Adding Role Mappings

1. Navigate to Administration → Active Directory
2. Scroll to "Group & Access Control"
3. Edit JSON in "Group Role Mappings":
   ```json
   {
     "Domain Admins": "Administrator",
     "New-Compliance-Group": "User"
   }
   ```
4. Save Configuration
5. Restart service

### Scenario 3: Restricting Access to Specific Groups

1. Navigate to Administration → Active Directory
2. Scroll to "Group & Access Control"
3. Enter in "Allowed Groups":
   ```
   Compliance-Team, IT-Security, Cyber-Defense
   ```
4. Save Configuration
5. Restart service

### Scenario 4: Troubleshooting Connection Issues

1. Navigate to Administration → Active Directory
2. Review current settings
3. Click "Test Connection"
4. Review error message
5. Adjust settings based on error
6. Test again until successful
7. Save Configuration

### Scenario 5: Switching from LDAP to LDAPS

1. Ensure DC has valid certificate
2. Navigate to Administration → Active Directory
3. Change LDAP Port from `389` to `636`
4. Check "Use SSL/TLS" ✓
5. Test Connection
6. Save Configuration
7. Restart service

## Error Messages and Solutions

### "Active Directory configuration saved successfully"
✅ **Success** - Settings have been saved to configuration files.

**Next Step:** Restart the application service.

### "Failed to save configuration: Access denied"
❌ **Error** - Application doesn't have write permission to configuration files.

**Solution:**
```powershell
# Grant write permissions to application
icacls "appsettings.Production.json" /grant "Users:M"
```

### "Connection test failed"
❌ **Error** - Cannot connect to Domain Controller with provided settings.

**Solutions:**
1. Verify LDAP Server hostname is correct
2. Test network connectivity: `Test-NetConnection dc.company.local -Port 636`
3. Check firewall rules
4. Verify service account credentials
5. Ensure Base DN matches your AD structure

### "Invalid JSON format in Group Role Mappings"
❌ **Error** - JSON syntax error in group mappings.

**Solution:** The JSON textarea auto-formats valid JSON on blur. Correct any syntax errors:
- Use double quotes `"` not single quotes `'`
- Ensure commas between entries (not after last entry)
- Check for missing braces `{` or `}`

## Advanced Features

### Auto-Formatting JSON
The Group Role Mappings textarea automatically formats valid JSON when you click outside the field. If JSON is invalid, it remains unchanged for you to correct.

### Real-Time Validation
Form fields are validated before submission:
- Required fields must be filled when AD is enabled
- Port must be between 1-65535
- Timeout must be between 5-300 seconds
- Passwords must match

### Test Without Saving
Use "Test Connection" to verify settings without committing changes. This is useful for:
- Testing different DCs
- Verifying service account credentials
- Confirming port accessibility
- Validating Base DN

## Security Best Practices

### 1. Access Control
Only users with the **Administrator** role can access AD configuration.

### 2. Password Handling
Service account passwords are stored in configuration files. Protect these files with appropriate file system permissions.

### 3. Use LDAPS
Always use LDAPS (port 636) in production to encrypt credentials in transit.

### 4. Service Account Permissions
Use a dedicated service account with minimal (read-only) permissions.

### 5. Audit Changes
All configuration changes are logged with the administrator's username:
```
[Information] Active Directory configuration updated by john.doe
```

### 6. Test Before Production
Use the Test Connection feature to validate settings before saving.

### 7. Backup Before Changes
Always backup configuration files before making changes.

## Limitations

### Restart Required
Changes require application restart to take effect. The configuration system reads settings on startup.

### Single Configuration
The interface manages a single AD configuration. Multiple forests/domains are not directly supported through the UI (but can be configured manually in JSON).

### Domain Controller Failover
For HA, configure DNS with multiple DC IPs. The interface accepts a single LDAP Server value, but you can use a DNS name that resolves to multiple DCs.

## Comparison: UI vs Manual Configuration

| Aspect | Web UI | Manual File Edit |
|--------|--------|------------------|
| **Ease of Use** | ✅ User-friendly form | ❌ Requires JSON knowledge |
| **Validation** | ✅ Real-time validation | ❌ Manual syntax checking |
| **Testing** | ✅ Built-in test button | ❌ Must restart to test |
| **Documentation** | ✅ Integrated help | ⚠️ Separate docs |
| **Automation** | ❌ Manual process | ✅ Script-friendly |
| **Remote Access** | ✅ Access from any browser | ❌ Requires server access |
| **Change Tracking** | ⚠️ Logged but not versioned | ✅ Can use version control |

**Recommendation:** Use Web UI for interactive configuration, manual editing for automated deployments.

## Troubleshooting the UI

### "Unauthorized" or 403 Error
**Cause:** You're not logged in as an Administrator.

**Solution:** Login with an Administrator account.

### Changes Not Applying
**Cause:** Service not restarted after saving.

**Solution:**
```powershell
Restart-Service "Cyber Team Compliance Suite"
```

### Form Shows Old Values After Save
**Cause:** Browser cache or service not restarted.

**Solution:**
1. Restart the service
2. Refresh the page (Ctrl+F5)

### Test Connection Always Fails
**Causes:**
- Network connectivity issues
- Firewall blocking LDAP ports
- Incorrect credentials
- Service doesn't have network access

**Solution:** Verify network connectivity and firewall rules from the server.

## Additional Resources

- **Full AD Guide:** `docs/ACTIVE_DIRECTORY_INTEGRATION.md`
- **Quick Start:** `docs/AD_QUICK_START.md`
- **Configuration Template:** `docs/AD_CONFIGURATION_TEMPLATE.json`
- **Built-in Help:** Click "Help" button on the AD configuration page

## Support

For assistance:
1. Click the **Help** button on the configuration page
2. Review application logs: `logs/app-*.log`
3. Check Windows Event Viewer for service errors
4. Consult the full documentation in the `docs/` folder
