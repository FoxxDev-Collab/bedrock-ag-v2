# BedrockAG - Cybersecurity Compliance Tracker

**Air-Gapped Compliance Tracking System for NIST 800-53, STIGs, and RMF**

Version: 1.0
.NET Version: 9.0
Deployment: Single-File Executable / Windows Service

---

## Overview

BedrockAG is a comprehensive cybersecurity compliance tracking application designed specifically for **air-gapped environments**. It helps security teams manage:

- **STIG Compliance** (Security Technical Implementation Guides)
- **NIST 800-53 Controls** (RMF - Risk Management Framework)
- **POAMs** (Plans of Action and Milestones)
- **Asset Management** with scan integration
- **CCI Mappings** (Control Correlation Identifiers)
- **Security Test Plans** (STPs)
- **Software Inventory** with licensing
- **Ports, Protocols, and Services Management** (PPSM)

---

## Key Features

### For Air-Gapped Environments
✅ **Single-file executable** - No .NET runtime installation required
✅ **Self-contained** - All dependencies included
✅ **SQLite database** - No external database server needed
✅ **Offline-first** - Works completely without internet
✅ **USB deployable** - Easy transfer to classified networks
✅ **Windows Service** - Runs as a system service

### Security Features
✅ **Hardened by default** - Secure cookie settings, security headers
✅ **Authentication & Authorization** - ASP.NET Core Identity with roles
✅ **Account lockout** - Protection against brute-force
✅ **CSRF protection** - Anti-forgery tokens on all forms
✅ **Audit trails** - Track who created/modified data
✅ **Session management** - 4-hour timeout with sliding expiration

### Compliance Features
- **STIG Library** - Import and manage STIG benchmarks (XCCDF)
- **CCI Control Library** - Import and map CCI controls (XML)
- **Asset Scanning** - Upload and parse STIG scan results (XCCDF)
- **NIST 800-53** - Track control implementation status
- **POAM Management** - Full lifecycle tracking with milestones
- **Security Test Plans** - Document testing procedures
- **Reporting** - Compliance dashboards and metrics

---

## Quick Start

### Prerequisites
- Windows Server 2019/2022 (target server)
- Administrator access
- .NET 9.0 SDK (build machine only)

### Deployment (Air-Gapped)

**1. Build on Internet-Connected Machine:**
```powershell
# Clone or extract source code
cd Cyber_Team_Compliance_Suite

# Build deployment package
.\publish.bat
```

**2. Transfer to Air-Gapped Server:**
```powershell
# Copy 'deploy' folder to USB drive
# Transfer USB to air-gapped server
# Copy to C:\BedrockAG\
```

**3. Install Windows Service:**
```powershell
# On air-gapped server (as Administrator)
cd C:\BedrockAG
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\install-service.ps1
```

**4. Access Application:**
```
Navigate to: https://localhost:5001
or: https://[server-ip]:5001
```

---

## Documentation

- **[DEPLOYMENT.md](DEPLOYMENT.md)** - Complete deployment guide
- **[SECURITY_TODO.md](SECURITY_TODO.md)** - Security implementation status
- **[SECURITY_ANALYSIS_REPORT.md](SECURITY_ANALYSIS_REPORT.md)** - Security audit results

---

## Project Structure

```
Cyber_Team_Compliance_Suite/
├── Controllers/          # MVC Controllers
├── Models/              # Data models and ViewModels
├── Views/               # Razor views
├── Services/            # Business logic (XML parsers, etc.)
├── Data/                # DbContext and migrations
├── Middleware/          # Custom middleware (security headers, setup check)
├── Constants/           # Constants (roles, etc.)
├── Extensions/          # Extension methods
├── wwwroot/             # Static files (CSS, JS, images)
├── Migrations/          # EF Core migrations
├── Program.cs           # Application entry point
├── appsettings.json     # Development configuration
├── appsettings.Production.json  # Production configuration
├── publish.bat          # Build script for single-file deployment
├── install-service.ps1  # Windows Service installation script
└── uninstall-service.ps1  # Windows Service removal script
```

---

## Technology Stack

- **Framework:** ASP.NET Core 9.0 (MVC)
- **Database:** SQLite 3.x
- **ORM:** Entity Framework Core 9.0
- **Authentication:** ASP.NET Core Identity
- **UI:** Bootstrap 5, Razor Views
- **Deployment:** Single-file self-contained executable
- **Runtime:** Windows Service

---

## Configuration

### Database
SQLite database file: `compliance_tracker.db`

Located in same directory as executable.

### Ports
- **HTTPS:** 5001 (default)
- **HTTP:** 5000 (default)

Change in `appsettings.Production.json`:
```json
{
  "Kestrel": {
    "Endpoints": {
      "Https": { "Url": "https://0.0.0.0:5001" },
      "Http": { "Url": "http://0.0.0.0:5000" }
    }
  }
}
```

### Allowed Hosts
Configure in `appsettings.Production.json`:
```json
{
  "AllowedHosts": "localhost;192.168.*"
}
```

---

## Service Management

```powershell
# Check status
Get-Service BedrockAG

# Start service
Start-Service BedrockAG

# Stop service
Stop-Service BedrockAG

# Restart service
Restart-Service BedrockAG

# View logs (Event Viewer)
eventvwr.msc  # Navigate to Windows Logs > Application
```

---

## Backup & Recovery

### Backup
```powershell
# Stop service
Stop-Service BedrockAG

# Backup database
Copy-Item C:\BedrockAG\compliance_tracker.db C:\Backups\

# Start service
Start-Service BedrockAG
```

### Restore
```powershell
# Stop service
Stop-Service BedrockAG

# Restore database
Copy-Item C:\Backups\compliance_tracker.db C:\BedrockAG\ -Force

# Start service
Start-Service BedrockAG
```

---

## Development

### Build Requirements
- .NET 9.0 SDK
- Visual Studio 2022 (optional) or VS Code
- Git (optional)

### Local Development
```powershell
# Restore packages
dotnet restore

# Run migrations
dotnet ef database update

# Run application
dotnet run
```

### Build for Production
```powershell
# Use included script
.\publish.bat

# Or manually
dotnet publish -c Release -r win-x64 --self-contained true
```

---

## Security

### Recent Security Improvements
- ✅ Consolidated migrations (1 clean migration)
- ✅ Secure cookie configuration (HttpOnly, Secure, SameSite)
- ✅ Security headers middleware
- ✅ Open redirect protection
- ✅ Mass assignment vulnerability fixes
- ✅ Session timeout reduced to 4 hours

### Security Status
**Overall Risk:** LOW (for air-gapped deployment)
**Critical Issues:** 0
**Production Ready:** YES

See [SECURITY_TODO.md](SECURITY_TODO.md) for details.

---

## Troubleshooting

### Service won't start
```powershell
# Check Event Viewer
Get-EventLog -LogName Application -Source ".NET Runtime" -Newest 10

# Check port availability
netstat -ano | findstr "5001"
```

### Can't access web interface
```powershell
# Check service is running
Get-Service BedrockAG

# Check firewall
Test-NetConnection -ComputerName localhost -Port 5001

# Add firewall rule if needed
New-NetFirewallRule -DisplayName "BedrockAG HTTPS" `
    -Direction Inbound -LocalPort 5001 -Protocol TCP -Action Allow
```

### Database issues
```powershell
# Verify database exists
Test-Path C:\BedrockAG\compliance_tracker.db

# Check for locks
# Restart service if needed
Restart-Service BedrockAG
```

---

## Support

For issues or questions:
1. Check [DEPLOYMENT.md](DEPLOYMENT.md) troubleshooting section
2. Review Event Viewer logs
3. Check [SECURITY_TODO.md](SECURITY_TODO.md) for known issues

---

## License

[Your License Here]

---

## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2025-10-22 | Initial release with single-file deployment |

---

**Maintained by:** BedrockAG Development Team
**Last Updated:** 2025-10-22
