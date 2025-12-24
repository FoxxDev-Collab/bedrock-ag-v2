# Add Custom Domain to Azure App Service
# Run this in Azure Cloud Shell or local Azure PowerShell with Azure CLI installed

# Variables - UPDATE THESE
$ResourceGroup = "your-resource-group-name"
$AppName = "bedrockag20251115000005-fdd4gchxf7ckhtcq"
$CustomDomain = "app.foxxcyber.com"

Write-Host "?? Adding custom domain to Azure App Service..." -ForegroundColor Cyan

# Step 1: Get domain verification ID
Write-Host "?? Getting domain verification ID..." -ForegroundColor Yellow
$verificationId = az webapp show `
  --name $AppName `
  --resource-group $ResourceGroup `
  --query customDomainVerificationId `
  --output tsv

Write-Host ""
Write-Host "? Domain Verification ID: $verificationId" -ForegroundColor Green
Write-Host ""
Write-Host "?? Add this TXT record in Cloudflare:" -ForegroundColor Yellow
Write-Host "   Type: TXT"
Write-Host "   Name: asuid.app (or asuid.subdomain if using different subdomain)"
Write-Host "   Content: $verificationId"
Write-Host "   TTL: Auto"
Write-Host ""
Write-Host "? Wait 5-15 minutes for DNS propagation, then press Enter to continue..."
Read-Host

# Step 2: Validate domain
Write-Host "?? Validating domain..." -ForegroundColor Yellow
az webapp config hostname add `
  --webapp-name $AppName `
  --resource-group $ResourceGroup `
  --hostname $CustomDomain

if ($LASTEXITCODE -eq 0) {
    Write-Host "? Domain added successfully!" -ForegroundColor Green
    
    # Step 3: Create managed certificate
    Write-Host ""
    Write-Host "?? Creating free managed SSL certificate..." -ForegroundColor Yellow
    az webapp config ssl create `
      --name $AppName `
      --resource-group $ResourceGroup `
      --hostname $CustomDomain
    
    if ($LASTEXITCODE -eq 0) {
        # Step 4: Bind certificate
        Write-Host "?? Binding certificate to domain..." -ForegroundColor Yellow
        $thumbprint = az webapp config ssl list `
          --resource-group $ResourceGroup `
          --query "[?name=='$CustomDomain'].thumbprint" `
          --output tsv
        
        az webapp config ssl bind `
          --name $AppName `
          --resource-group $ResourceGroup `
          --certificate-thumbprint $thumbprint `
          --ssl-type SNI
        
        Write-Host ""
        Write-Host "? SSL certificate created and bound!" -ForegroundColor Green
    } else {
        Write-Host "??  SSL certificate creation failed. You can add it manually in Azure Portal." -ForegroundColor Yellow
    }
    
    # Step 5: Enable HTTPS Only
    Write-Host ""
    Write-Host "?? Enabling HTTPS Only..." -ForegroundColor Yellow
    az webapp update `
      --name $AppName `
      --resource-group $ResourceGroup `
      --https-only true
    
    Write-Host ""
    Write-Host "? Configuration complete!" -ForegroundColor Green
    Write-Host ""
    Write-Host "?? Your custom domain: https://$CustomDomain" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "?? Next steps:" -ForegroundColor Yellow
    Write-Host "1. Wait 15-30 minutes for SSL certificate provisioning"
    Write-Host "2. Visit https://$CustomDomain"
    Write-Host "3. Verify green padlock appears"
    Write-Host ""
    Write-Host "?? Check SSL certificate status:" -ForegroundColor Yellow
    Write-Host "   https://www.ssllabs.com/ssltest/analyze.html?d=$CustomDomain"
    
} else {
    Write-Host ""
    Write-Host "? Domain validation failed!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Possible issues:" -ForegroundColor Yellow
    Write-Host "1. DNS records not propagated yet (wait longer)"
    Write-Host "2. TXT record not added correctly in Cloudflare"
    Write-Host "3. CNAME record is proxied (should be 'DNS only')"
    Write-Host ""
    Write-Host "?? Verify DNS records:" -ForegroundColor Yellow
    Write-Host "   nslookup $CustomDomain"
    Write-Host "   nslookup -type=TXT asuid.$CustomDomain"
}
