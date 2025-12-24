# BedrockAG Self-Signed Certificate Guide

## Quick Start (3 Steps)

### Step 1: Create Self-Signed Certificate
```powershell
# Run PowerShell as Administrator
cd "d:\Dev Projects\Cyber_Team_Compliance_Suite\Installer"
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\create-self-signed-cert.ps1
```

**Output:**
- `BedrockAG-CodeSigning.pfx` (Private key - for signing)
- `BedrockAG-CodeSigning.cer` (Public key - for distribution)
- `CERTIFICATE_README.txt` (Instructions)

**Password:** `BedrockAG2025!`

---

### Step 2: Build and Sign MSI
```powershell
# Build the MSI installer
cd ..
.\publish.bat
# Press Y when asked about building MSI

# Sign the MSI
.\sign-installer.bat
```

**Output:**
- `Installer\BedrockAG-Setup.msi` (Signed)

---

### Step 3: Install Certificate on Target Machines

On **each air-gapped server** where you'll install BedrockAG:

#### Option A: GUI Method (Easiest)
1. Copy `Installer\BedrockAG-CodeSigning.cer` to the server
2. Double-click the `.cer` file
3. Click "Install Certificate"
4. Select "Local Machine" → Next
5. Select "Place all certificates in the following store"
6. Click "Browse" → Select "Trusted Root Certification Authorities"
7. Click OK → Next → Finish
8. **Repeat steps 2-7**, but select "Trusted Publishers" in step 6

#### Option B: PowerShell Method (Faster)
```powershell
# Run as Administrator
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\Root
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPublisher
```

---

## What You Get

### Before Installing Certificate
When you run `BedrockAG-Setup.msi`:
- ⚠️ Windows shows "Unknown Publisher" warning
- ⚠️ Users must click through security prompts

### After Installing Certificate
When you run `BedrockAG-Setup.msi`:
- ✅ Shows "Publisher: BedrockAG"
- ✅ No warnings (trusted installation)
- ✅ Professional appearance

---

## For Air-Gapped Deployment

### On Build Machine (Internet-Connected)
```powershell
# 1. Create certificate (one time)
cd Installer
.\create-self-signed-cert.ps1

# 2. Build and sign MSI
cd ..
.\publish.bat     # Press Y for MSI
.\sign-installer.bat

# 3. Copy to USB:
#    - Installer\BedrockAG-Setup.msi (signed)
#    - Installer\BedrockAG-CodeSigning.cer (certificate)
```

### On Air-Gapped Servers
```powershell
# 1. Install certificate (one time per server)
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\Root
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPublisher

# 2. Install application
.\BedrockAG-Setup.msi
# No warnings! Trusted installation
```

---

## Certificate Management

### Certificate Details
- **Type:** Self-Signed Code Signing
- **Subject:** CN=BedrockAG Code Signing, O=BedrockAG, C=US
- **Valid For:** 5 years
- **Algorithm:** SHA256
- **Key Length:** 2048-bit RSA

### Security Notes
- ✅ **Keep `.pfx` file secure** - Anyone with it can sign code as "BedrockAG"
- ✅ **Distribute only `.cer` file** - Public key is safe to share
- ✅ **Use strong password** - Default is `BedrockAG2025!` (change if needed)
- ✅ **Backup certificate** - Store `.pfx` securely

### Changing the Password
```powershell
# If you want a different password, edit create-self-signed-cert.ps1:
# Line 52: Change "BedrockAG2025!" to your password
# Then update sign-installer.bat line 41 to match
```

---

## Troubleshooting

### "signtool not found"
**Solution:** Install Windows SDK
- Download: https://developer.microsoft.com/en-us/windows/downloads/windows-sdk/
- Or find signtool.exe and add to PATH:
  - Common location: `C:\Program Files (x86)\Windows Kits\10\bin\10.0.xxxxx.0\x64\`

### "Timestamp server unavailable" (Air-Gapped)
**Solution:** Sign without timestamp
```powershell
signtool sign /f "Installer\BedrockAG-CodeSigning.pfx" /p "BedrockAG2025!" /fd SHA256 "Installer\BedrockAG-Setup.msi"
```

### "Certificate not trusted" on target machine
**Solution:** Install certificate to both stores
```powershell
# Must install to BOTH stores:
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\Root
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPublisher
```

### Verify Certificate is Installed
```powershell
# Check Trusted Root
Get-ChildItem Cert:\LocalMachine\Root | Where-Object {$_.Subject -like "*BedrockAG*"}

# Check Trusted Publishers
Get-ChildItem Cert:\LocalMachine\TrustedPublisher | Where-Object {$_.Subject -like "*BedrockAG*"}
```

### Verify MSI Signature
```powershell
signtool verify /pa /v "Installer\BedrockAG-Setup.msi"
```

---

## Group Policy Deployment (With Self-Signed)

### 1. Distribute Certificate via GPO
```
Computer Configuration
  → Policies
    → Windows Settings
      → Security Settings
        → Public Key Policies
          → Trusted Root Certification Authorities
            → Import... → BedrockAG-CodeSigning.cer

Repeat for "Trusted Publishers"
```

### 2. Deploy MSI via GPO
```
Computer Configuration
  → Policies
    → Software Settings
      → Software Installation
        → New → Package → BedrockAG-Setup.msi
```

---

## When to Use Self-Signed vs Commercial

### Self-Signed Good For:
- ✅ Testing and development
- ✅ Internal air-gapped networks
- ✅ Organizations with centralized certificate management
- ✅ Short-term deployments
- ✅ Cost-sensitive projects

### Commercial Certificate Better For:
- ✅ External distribution
- ✅ Multiple organizations
- ✅ Long-term deployments
- ✅ Government contracts (often required)
- ✅ Maximum trust and credibility

---

## Upgrading to Commercial Certificate Later

When you get a commercial certificate:

### 1. Sign with New Certificate
```powershell
signtool sign /f "CommercialCert.pfx" /p "password" /fd SHA256 /t http://timestamp.digicert.com "Installer\BedrockAG-Setup.msi"
```

### 2. No Need to Remove Self-Signed
- Commercial certificate automatically trusted
- No changes needed on target machines
- Self-signed certificate can remain installed

---

## File Reference

### Created by create-self-signed-cert.ps1
```
Installer/
├── BedrockAG-CodeSigning.pfx       # Private key (KEEP SECURE!)
├── BedrockAG-CodeSigning.cer       # Public key (distribute this)
└── CERTIFICATE_README.txt          # Instructions
```

### Used by sign-installer.bat
- Reads: `Installer\BedrockAG-CodeSigning.pfx`
- Signs: `Installer\BedrockAG-Setup.msi`

### Distribute to Target Machines
- `Installer\BedrockAG-CodeSigning.cer` (certificate)
- `Installer\BedrockAG-Setup.msi` (signed installer)

---

## Complete Workflow Example

### On Build Machine
```powershell
# One-time setup
cd "d:\Dev Projects\Cyber_Team_Compliance_Suite"
cd Installer
.\create-self-signed-cert.ps1

# Each release
cd ..
.\publish.bat           # Build app + MSI
.\sign-installer.bat    # Sign MSI

# Copy to USB
# - Installer\BedrockAG-Setup.msi
# - Installer\BedrockAG-CodeSigning.cer
```

### On Each Air-Gapped Server (One Time)
```powershell
# Install certificate
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\Root
Import-Certificate -FilePath "BedrockAG-CodeSigning.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPublisher
```

### On Each Air-Gapped Server (Each Update)
```powershell
# Install application
.\BedrockAG-Setup.msi
# Click through wizard - no warnings!
```

---

## FAQ

**Q: Do I need to install the certificate on every server?**
A: Yes, each server needs the certificate installed to Trusted Root and Trusted Publishers. But you only do this once per server.

**Q: Can I use Group Policy to distribute the certificate?**
A: Yes! See "Group Policy Deployment" section above.

**Q: What if the certificate expires?**
A: Create a new one with `create-self-signed-cert.ps1`, sign the MSI with the new cert, and distribute the new `.cer` file.

**Q: Can users install the MSI without admin rights?**
A: No, MSI installers that install Windows Services require admin rights.

**Q: Is this secure enough for government use?**
A: For internal air-gapped networks, yes. For external distribution or DoD networks, use a commercial or DoD ECA certificate.

**Q: Do I need to renew this certificate?**
A: The certificate is valid for 5 years. You can create a new one when it expires.

---

**Questions? See [Installer/INSTALLER_README.md](Installer/INSTALLER_README.md) for more details.**
