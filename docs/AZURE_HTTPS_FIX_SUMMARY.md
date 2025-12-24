# Azure App Service HTTPS Configuration Fix - UPDATED

## Problem
The application was failing to start on Azure App Service with the error:
```
System.InvalidOperationException: Unable to configure HTTPS endpoint. No server certificate was specified, and the default developer certificate could not be found or is out of date.
```

## Root Cause Identified
The issue was **configuration file merging**:

1. `appsettings.Production.json` defined **both HTTP and HTTPS endpoints** in Kestrel
2. `appsettings.AzureAppService.json` was loaded after, but **ASP.NET Core merges configuration sections** rather than replacing them
3. Result: The HTTPS endpoint from Production config was **still active** even though Azure config tried to override it
4. Azure App Service doesn't have certificates configured since it handles SSL at the platform level

### Configuration Loading Order
```
appsettings.json
    ?
appsettings.Production.json  ? Has "Https" endpoint defined!
    ?
appsettings.AzureAppService.json  ? Only adds "Http", doesn't remove "Https"
    ?
MERGED RESULT = Both HTTP and HTTPS endpoints active ?
```

## The Fix

### What Changed in `Program.cs`
```csharp
if (isAzureAppServiceDetected)
{
    builder.Configuration.AddJsonFile("appsettings.AzureAppService.json", optional: true, reloadOnChange: true);
    
    // CRITICAL FIX: Disable Kestrel configuration loader entirely
    builder.WebHost.UseKestrel(options =>
    {
        // This prevents loading endpoints from ANY appsettings.json files
        options.ConfigurationLoader = null;
    });
    
    // Then explicitly configure HTTP-only endpoint
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.ListenAnyIP(8080); // HTTP only - Azure handles HTTPS
    });
}
```

### Key Changes:
1. ? **Disabled Kestrel configuration loader** - Prevents loading endpoints from config files
2. ? **Explicitly configured HTTP-only listener** on port 8080
3. ? **Cookie policy set to None** for Azure (TLS termination at load balancer)
4. ? **Disabled HSTS** for Azure App Service
5. ? **Removed HTTPS redirection** for Azure

## How Azure App Service Works

```
Internet (HTTPS:443)
    ?
Azure Load Balancer/Front Door  ? SSL/TLS Termination HERE
    ? (adds X-Forwarded-Proto: https header)
Your App (HTTP:8080 internally)
```

**Your app never sees HTTPS directly** - it only receives HTTP on port 8080, with headers indicating the original protocol.

## Why Configuration Merging Was the Problem

ASP.NET Core configuration system **merges** objects by default:

| File | Endpoints | Result |
|------|-----------|--------|
| appsettings.Production.json | `{ Http, Https }` | Both registered |
| appsettings.AzureAppService.json | `{ Http }` | **Adds** to existing, doesn't replace |
| **Final merged config** | `{ Http, Https }` | ? HTTPS still active! |

### The Only Way to Fix It
**Programmatic configuration** with `ConfigurationLoader = null` to completely bypass file-based endpoint configuration.

## Testing Checklist

After deploying these changes:

- [ ] Application starts successfully without certificate errors
- [ ] Can access site via HTTPS (e.g., https://yourapp.azurewebsites.net)
- [ ] Database migrations run successfully  
- [ ] Static files load correctly
- [ ] Login/authentication works
- [ ] Check logs: Azure Portal ? App Service ? Log stream

## Additional Production Hardening

### 1. Secure Connection String
Update in Azure Portal ? Configuration ? Connection strings:
```
Name: DefaultConnection
Value: Data Source=bedrock.db;Password=YOUR_SECURE_PRODUCTION_PASSWORD_HERE
Type: Custom
```

### 2. Disable Detailed Error Logging
In `web.config`, after confirming it works:
```xml
<aspNetCore ... stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout" ...>
```

### 3. Enable HTTPS Only in Azure
Azure Portal ? Your App Service ? TLS/SSL settings ? HTTPS Only: **On**

### 4. Consider Azure SQL Instead of SQLite
For production with multiple instances, SQLite's file-based model has limitations:
- No concurrent writes across multiple App Service instances
- Consider Azure SQL Database for better scalability

## Why It Works Locally But Not Azure

| Aspect | Local (IIS/Kestrel) | Azure App Service |
|--------|-------------------|-------------------|
| **HTTPS Config** | App configures directly | ? Must disable in app |
| **Certificate** | Dev cert or IIS cert | ? Managed by Azure platform |
| **Endpoint** | HTTPS on 443, HTTP on 80 | HTTP on 8080 only |
| **Config Files** | Production config works | ? Conflicts with Azure expectations |
| **TLS Termination** | In-app | At Azure Load Balancer |

## Key Takeaway
**Azure App Service requires your app to listen on HTTP only.** Any HTTPS configuration in your app will cause this certificate error. The fix required **programmatic configuration** to completely bypass file-based Kestrel endpoint settings.

---

## Technical Details for Reference

### Kestrel Configuration Precedence (Normal):
1. appsettings.json
2. appsettings.{Environment}.json  
3. Environment variables
4. Command-line arguments
5. **Programmatic configuration (ConfigureKestrel)** ? Highest precedence

### Why `ConfigurationLoader = null` Works:
- Tells Kestrel: "Ignore all appsettings.json endpoint configurations"
- Then `ConfigureKestrel()` becomes the **only** source of endpoint configuration
- Result: Clean slate with only HTTP:8080 configured
