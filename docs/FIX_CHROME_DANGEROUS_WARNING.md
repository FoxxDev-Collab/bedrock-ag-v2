# Fix Chrome "Dangerous Site" Warning

## Current Issue
Chrome is flagging your site as "Dangerous" at:
`https://bedrockag20251115000005-fdd4gchxf7ckhtcq.canadacentral-01.azurewebsites.net`

## Why This Happens
1. **Azure's wildcard certificate** (*.azurewebsites.net) is sometimes flagged
2. **Mixed content warnings** - HTTP resources loaded on HTTPS page
3. **Missing HSTS header** at the Azure platform level
4. **Long subdomain name** triggers heuristic warnings

## Solutions (Apply in Order)

### ? Step 1: Enable HTTPS Only in Azure Portal

1. Open **Azure Portal** ? Your App Service
2. Go to **Settings** ? **Configuration** ? **General settings**
3. Set **HTTPS Only** to **On**
4. Click **Save** at the top
5. Wait for restart

**This forces all HTTP traffic to HTTPS.**

### ? Step 2: Configure TLS/SSL Settings

1. Go to **Settings** ? **TLS/SSL settings**
2. Set **Minimum TLS Version** to **1.2**
3. Ensure **HTTPS Only** is **On**
4. Click **Save**

### ? Step 3: Update Application Settings

Add these in **Configuration** ? **Application settings**:

| Name | Value | Purpose |
|------|-------|---------|
| `ASPNETCORE_HTTPS_PORT` | `443` | Configure HTTPS port |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` | Enable forwarded headers |

Click **Save** and restart.

### ? Step 4: Clear Browser Cache

After making changes:

1. **Clear Chrome cache:**
   - Press `Ctrl+Shift+Delete`
   - Select "Cached images and files"
   - Click "Clear data"

2. **Hard refresh the page:**
   - Press `Ctrl+F5` or `Ctrl+Shift+R`

3. **Try incognito mode:**
   - Press `Ctrl+Shift+N`
   - Visit your site

### ? Step 5: Add Custom Domain (Best Long-Term Solution)

The default `*.azurewebsites.net` domain can trigger warnings due to the wildcard certificate and long subdomain name.

#### Option A: Use a Custom Domain (Recommended)

1. **Purchase a domain** (e.g., `bedrockag.com`)

2. **Add custom domain in Azure:**
   - Azure Portal ? Your App Service ? **Custom domains**
   - Click **Add custom domain**
   - Enter your domain (e.g., `app.bedrockag.com`)
   - Follow DNS configuration steps:
     - Add CNAME record: `app` ? `bedrockag20251115000005-fdd4gchxf7ckhtcq.canadacentral-01.azurewebsites.net`
     - Or A record pointing to Azure's IP

3. **Enable free managed certificate:**
   - Go to **TLS/SSL settings**
   - Click **Private Key Certificates (.pfx)**
   - Click **Create App Service Managed Certificate**
   - Select your custom domain
   - Click **Create**
   - Go to **Custom domains**
   - Click **Add binding**
   - Select your domain and the managed certificate
   - Choose **SNI SSL**
   - Click **Add binding**

**Result:** You get a trusted SSL certificate from DigiCert (free) and no more warnings!

#### Option B: Use App Service Default Domain (If Can't Get Custom Domain)

If you can't get a custom domain, try this Azure CLI command to get a shorter subdomain:

```bash
# Rename your app service to a shorter name
az webapp update --name bedrockag --resource-group <your-resource-group>
```

### ? Step 6: Verify SSL Certificate

Check your SSL certificate at:
https://www.ssllabs.com/ssltest/

Enter your URL and click **Submit**. You should see:
- **Rating:** A or A+
- **Certificate:** Valid and trusted
- **HSTS:** Enabled

### ? Step 7: Check for Mixed Content

1. Open your site in Chrome
2. Press `F12` to open DevTools
3. Go to **Console** tab
4. Look for warnings like:
   ```
   Mixed Content: The page at 'https://...' was loaded over HTTPS,
   but requested an insecure resource 'http://...'
   ```

If you see these, update your code to use HTTPS URLs or relative URLs.

## Quick Verification Checklist

After applying the fixes:

- [ ] Visit your site in Chrome
- [ ] No "Not Secure" or "Dangerous" warning
- [ ] Green padlock in address bar
- [ ] Press F12 ? Console ? No mixed content warnings
- [ ] Press F12 ? Security tab ? Shows "Secure connection"
- [ ] Test in incognito mode

## Why Chrome Shows "Dangerous"

Chrome uses multiple factors:

| Factor | Status | Fix |
|--------|--------|-----|
| **Valid SSL Certificate** | ? Azure provides | Already working |
| **HTTPS Only** | ? Not enforced | Enable in Azure Portal |
| **HSTS Header** | ? Added | Code updated |
| **Mixed Content** | ?? Possible | Check console |
| **Domain Trust** | ?? Wildcard cert | Use custom domain |

## Expected Timeline

- **Steps 1-3:** Immediate (5 minutes)
- **Step 4:** Immediate
- **Step 5 (Custom Domain):** 1-2 hours (DNS propagation)
- **Step 6:** 5 minutes to check

## Alternative: Accept the Warning (Not Recommended)

If you want users to access despite the warning:

1. Click **Advanced** on the warning page
2. Click **Proceed to bedrockag... (unsafe)**

**BUT THIS IS NOT RECOMMENDED FOR PRODUCTION!**

## What I Changed in Your Code

Updated `Middleware/SecurityHeadersMiddleware.cs` to:
- ? Add `Strict-Transport-Security` (HSTS) header
- ? Add `upgrade-insecure-requests` CSP directive
- ? Allow WebSocket connections for SignalR
- ? Detect Azure environment automatically

## Next Steps

1. **Apply Azure Portal settings** (Steps 1-3)
2. **Deploy the updated code** (git push)
3. **Clear browser cache** and test
4. **Consider custom domain** for long-term solution

## Testing

After applying fixes, test at:
- https://www.ssllabs.com/ssltest/
- https://securityheaders.com/

Both should show good ratings.

---

**Most Important:** Enable "HTTPS Only" in Azure Portal (Step 1) - this alone often fixes the issue!
