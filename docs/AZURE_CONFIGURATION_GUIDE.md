# Azure App Service Configuration Settings

## Application Settings to Add in Azure Portal

Go to: **Azure Portal** ? **Your App Service** ? **Configuration** ? **Application settings**

### Recommended Settings

| Name | Value | Purpose |
|------|-------|---------|
| `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES` | _(leave empty or remove)_ | Suppress Azure hosting startup assembly warning |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Already set via web.config, but can override here |
| `WEBSITE_TIME_ZONE` | `Eastern Standard Time` | Set timezone (adjust as needed) |

### Optional: Suppress Hosting Startup Warning Completely

If you want to completely eliminate the hosting startup warning, add:

**Name:** `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES`  
**Value:** _(blank)_

This tells ASP.NET Core not to try loading any hosting startup assemblies.

### Connection String (REQUIRED for Production)

Go to: **Configuration** ? **Connection strings** ? **New connection string**

| Name | Value | Type |
|------|-------|------|
| `DefaultConnection` | `Data Source=bedrock.db;Password=YOUR_SECURE_PASSWORD_HERE` | Custom |

?? **Important:** Change `YOUR_SECURE_PASSWORD_HERE` to a strong password (16+ characters, mixed case, numbers, symbols)

### General Settings

Go to: **Configuration** ? **General settings**

| Setting | Recommended Value | Purpose |
|---------|------------------|---------|
| **HTTPS Only** | On | Force HTTPS connections |
| **Platform** | 64 Bit | Better performance |
| **Always On** | On | Keep app warm (prevents cold starts) |
| **ARR Affinity** | Off | Better load balancing for stateless apps |

### TLS/SSL Settings

Go to: **TLS/SSL settings**

| Setting | Recommended Value |
|---------|------------------|
| **Minimum TLS Version** | 1.2 |
| **HTTPS Only** | On |

## How to Apply These Settings

1. Open Azure Portal
2. Navigate to your App Service
3. Go to **Configuration** in the left menu
4. Add/modify the settings above
5. Click **Save** at the top
6. Click **Continue** when prompted about restart
7. Your app will restart with the new settings

## Verify Changes

After applying settings:

1. **Check logs:** Configuration ? Log stream
2. **Test app:** Visit https://yourapp.azurewebsites.net
3. **Verify warnings are gone:** Check log stream for reduced warnings

## Current Status

? **App is running successfully**  
? **Database migrations applied**  
? **HTTP endpoint working on port 8080**  
?? **Minor warnings present (non-critical)**  
?? **Need to update production connection string password**

---

**Next Steps:**
1. Apply the configuration settings above
2. Update the database password
3. Monitor the application for 24 hours
4. Consider migrating to Azure SQL Database for better scalability
