# Azure App Service HTTPS Configuration Script
# Run this in Azure Cloud Shell (PowerShell) or local Azure PowerShell

# Variables - UPDATE THESE
$ResourceGroup = "your-resource-group-name"
$AppName = "bedrockag20251115000005-fdd4gchxf7ckhtcq"
$Location = "canadacentral"

Write-Host "?? Configuring Azure App Service for HTTPS..." -ForegroundColor Cyan

# Step 1: Enable HTTPS Only
Write-Host "? Enabling HTTPS Only..." -ForegroundColor Green
az webapp update `
  --name $AppName `
  --resource-group $ResourceGroup `
  --https-only true

# Step 2: Set minimum TLS version to 1.2
Write-Host "? Setting minimum TLS version to 1.2..." -ForegroundColor Green
az webapp config set `
  --name $AppName `
  --resource-group $ResourceGroup `
  --min-tls-version 1.2

# Step 3: Add application settings
Write-Host "? Adding application settings..." -ForegroundColor Green
az webapp config appsettings set `
  --name $AppName `
  --resource-group $ResourceGroup `
  --settings `
    ASPNETCORE_HTTPS_PORT=443 `
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Step 4: Restart the app
Write-Host "? Restarting app service..." -ForegroundColor Green
az webapp restart `
  --name $AppName `
  --resource-group $ResourceGroup

Write-Host ""
Write-Host "? Configuration complete!" -ForegroundColor Green
Write-Host ""
Write-Host "?? Your app URL: https://$AppName.azurewebsites.net" -ForegroundColor Cyan
Write-Host ""
Write-Host "?? Next steps:" -ForegroundColor Yellow
Write-Host "1. Clear your browser cache (Ctrl+Shift+Delete)"
Write-Host "2. Visit your site in incognito mode"
Write-Host "3. Check for green padlock in address bar"
Write-Host ""
Write-Host "?? Test SSL configuration at:" -ForegroundColor Yellow
Write-Host "   https://www.ssllabs.com/ssltest/analyze.html?d=$AppName.azurewebsites.net"
