# Quick Fix Reference: Azure HTTPS Error

## The Error You Saw
```
System.InvalidOperationException: Unable to configure HTTPS endpoint. 
No server certificate was specified...
```

## The Problem
`appsettings.Production.json` has HTTPS endpoint ? Config files merge ? HTTPS still active on Azure ? No certificate available ? CRASH

## The Fix (Already Applied)
**Program.cs line ~17-27:**
```csharp
if (isAzureAppServiceDetected)
{
    builder.Configuration.AddJsonFile("appsettings.AzureAppService.json", optional: true, reloadOnChange: true);
    
    // Kill all config-file-based endpoints
    builder.WebHost.UseKestrel(options =>
    {
        options.ConfigurationLoader = null;  // ? THE MAGIC LINE
    });
    
    // Set up HTTP-only
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.ListenAnyIP(8080);
    });
}
```

## What To Do Now
1. **Commit and push** these changes
2. **Deploy to Azure** (GitHub Actions or manual)
3. **Check logs** in Azure Portal ? Log stream
4. **Verify app loads** at https://yourapp.azurewebsites.net

## If It Still Fails
Check that `appsettings.Production.json` is included in your deployment:
```bash
# In your project directory
dir appsettings.*.json
```

Should see:
- appsettings.json ?
- appsettings.Development.json ?
- appsettings.Production.json ?
- appsettings.AzureAppService.json ?

## Environment Detection
Azure is detected by these environment variables:
- `WEBSITE_INSTANCE_ID` (set by Azure)
- `WEBSITE_SITE_NAME` (set by Azure)

You can verify in Azure Portal ? Configuration ? Application settings

## One-Liner Explanation
**Azure handles HTTPS, your app must use HTTP only, but config files kept adding HTTPS back, so we disabled config-based endpoints entirely.**

---
Last Updated: 2025-01-XX
