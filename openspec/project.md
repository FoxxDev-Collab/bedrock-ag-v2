# Project Context

## Purpose

BedrockAG is an air-gapped cybersecurity compliance tracking application designed for classified and secure environments. The system manages:

- **STIG Compliance** (Security Technical Implementation Guides)
- **NIST 800-53 Controls** (Risk Management Framework / RMF)
- **POAMs** (Plans of Action and Milestones)
- **Asset Management** with XCCDF scan integration
- **CCI Mappings** (Control Correlation Identifiers)
- **Security Test Plans** (STPs) with evidence management
- **Software Inventory** with licensing and PPSM (Ports, Protocols, and Services Management)
- **Continuous Monitoring** strategies and activities
- **Evidence Locker** for compliance documentation
- **Document Center** for centralized document management
- **Team Collaboration** with messaging and task boards

### Key Goals
- Enable compliance tracking in environments without internet connectivity
- Provide comprehensive audit trails and security controls
- Support STIG-compliant password policies and authentication
- Facilitate team collaboration for security operations
- Centralize compliance evidence and documentation

## Tech Stack

### Core Framework
- **ASP.NET Core 8.0** (MVC pattern)
- **.NET 8.0** (Target framework)
- **C# 12** with nullable reference types enabled

### Database & ORM
- **SQLite 3.x** with **SQLCipher** (encrypted database for STIG SC-28 compliance)
- **Entity Framework Core 8.0**
- Database migrations for schema management

### Authentication & Security
- **ASP.NET Core Identity** for authentication and authorization
- **Active Directory** integration (optional, configurable)
- Custom password validators for STIG IA-5(1) compliance
- Role-based access control (Administrator, User roles)

### Frontend
- **Razor Views** (server-side rendering)
- **Bootstrap 5** for UI components
- **jQuery** for client-side interactions
- **SignalR** for real-time messaging and notifications

### Deployment
- **Windows Service** deployment model
- **IIS** deployment support
- Self-contained publishing (includes .NET runtime)
- No external dependencies required for air-gapped operation

### Development Tools
- **Visual Studio 2022** / VS Code
- **Git** for version control
- **PowerShell** scripts for deployment and service management

## Project Conventions

### Code Style

#### Naming Conventions
- **Namespace**: `Compliance_Tracker` (root namespace for all code)
- **Private fields**: Prefix with underscore (`_logger`, `_context`, `_userManager`)
- **Async methods**: Suffix with `Async` is optional but preferred
- **Controllers**: Suffix with `Controller` (`HomeController`, `POAMController`)
- **Services**: Suffix with `Service` (`CCIXmlParserService`, `FileStorageService`)
- **ViewModels**: Suffix with `ViewModel` or end with `Models` for collections

#### C# Conventions
- **Null handling**: Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- **Implicit usings**: Enabled for common namespaces
- **Async/await**: Use async patterns for all I/O operations
- **Dependency injection**: Constructor injection for all services
- **Readonly fields**: Use `readonly` for injected dependencies

#### Formatting
- **Indentation**: 4 spaces (standard C# convention)
- **Braces**: Opening brace on same line for methods, new line for types
- **Line length**: No strict limit, but prefer readable line breaks
- **File organization**: Using statements → namespace → class definition

### Architecture Patterns

#### MVC (Model-View-Controller)
- **Controllers**: Handle HTTP requests, coordinate between services and views
- **Models**: Entity models (database) and ViewModels (UI data transfer)
- **Views**: Razor views in `Views/` folder, organized by controller name

#### Service Layer
- **Services**: Business logic and specialized operations
  - XML parsing services (`CCIXmlParserService`, `XCCDFParserService`, `ChecklistParserService`)
  - File management (`FileStorageService`, `FileValidationService`)
  - Authentication (`ActiveDirectoryService`, `PasswordPolicyService`)
  - Progress tracking (`ImportProgressService` - Singleton for state management)

#### Repository Pattern
- **DbContext**: `ApplicationDbContext` serves as repository
- **Direct DbContext usage**: Controllers and services access context directly
- **DbSet properties**: Each entity type exposed as `DbSet<T>`

#### Middleware
- **Security Headers**: Custom middleware for HTTP security headers (HSTS, CSP, etc.)
- **Setup Check**: Ensures initial setup is complete before allowing access
- **Authentication**: ASP.NET Core Identity middleware
- **Authorization**: Role-based authorization

#### Dependency Injection
- **Scoped services**: Most services (per-request lifetime)
- **Singleton services**: `ImportProgressService` (shared state)
- **Configuration**: Options pattern for `ActiveDirectorySettings`, `EvidenceLocker` config

### Testing Strategy

#### Current State
- **Manual testing**: Primary testing method
- **No automated tests**: Unit tests, integration tests not currently implemented

#### Future Testing Goals
- Unit tests for service layer (XML parsers, validators, file operations)
- Integration tests for controllers and database operations
- Security testing for authentication and authorization flows
- Consider xUnit or NUnit framework when implementing tests

### Git Workflow

#### Branching Strategy
- **Main branch**: `main` (production-ready code)
- **Feature branches**: Create from main for new features (currently using direct commits)
- **No formal branch naming**: Consider adopting `feature/`, `bugfix/`, `hotfix/` prefixes

#### Commit Conventions
- **Descriptive messages**: Clear, concise commit messages describing changes
- **Examples from history**:
  - "Implement DeleteStrategy functionality with authorization checks and UI updates"
  - "Add CalendarEvent model and integrate into ApplicationDbContext"
  - "Add Document Center view and JavaScript functionality"
- **Message style**: Imperative mood (e.g., "Add feature" not "Added feature")
- **Multi-word topics**: Lowercase descriptive phrases (e.g., "con mon wip", "chat improvements")

#### Deployment Process
- Build and publish using `dotnet publish` or batch scripts
- Create deployment packages in `Deployment/` folder
- Transfer to air-gapped servers via USB/physical media
- Install as Windows Service or deploy to IIS

## Domain Context

### Cybersecurity Compliance Terminology

#### STIG (Security Technical Implementation Guide)
- DoD security configuration standards for IT systems
- XCCDF format XML files containing benchmarks and rules
- Vulnerability categories (CAT I, CAT II, CAT III)
- Finding statuses: Open, Not Reviewed, Not Applicable, Not a Finding

#### NIST 800-53 Controls
- Federal security and privacy controls for information systems
- Control families (AC, AU, IA, SC, etc.)
- Implementation status tracking
- RMF (Risk Management Framework) integration

#### CCI (Control Correlation Identifier)
- Maps STIG rules to NIST 800-53 controls
- Provides traceability between different compliance frameworks
- XML-based library maintained by DISA

#### POAM (Plan of Action and Milestones)
- Documents security weaknesses and remediation plans
- Tracks milestones, responsible parties, and deadlines
- Evidence attachment and status tracking
- Integration with vulnerability findings

#### STP (Security Test Plan)
- Documents test procedures for security controls
- Test cases with expected results
- Evidence linking for test execution
- Supports compliance validation

#### RMF (Risk Management Framework)
- NIST framework for managing security and privacy risk
- Six-step process: Categorize, Select, Implement, Assess, Authorize, Monitor
- Continuous monitoring activities

#### PPSM (Ports, Protocols, and Services Management)
- Inventory of network services and open ports
- Risk assessment for each service
- Compliance verification

### Business Context
- **Target users**: Security teams, compliance officers, system administrators
- **Environment**: Air-gapped, classified networks (SIPRNET, JWICS, etc.)
- **Compliance frameworks**: DISA STIGs, NIST 800-53, DoD RMF
- **Audit requirements**: Complete audit trails, evidence retention

## Important Constraints

### Technical Constraints
- **Air-gapped deployment**: No internet connectivity during runtime
- **Windows-only**: Application designed for Windows Server environments
- **Self-contained**: Must include all dependencies (no external .NET runtime installation)
- **SQLite limitations**: No concurrent write operations, schema migrations must be carefully managed
- **File-based database**: Database portability but potential locking issues

### Security Constraints (STIG Compliance)
- **IA-5(1)**: Password complexity (15 chars for privileged, 8 for standard users)
- **AC-2**: Account lockout after 5 failed attempts, 15-minute lockout period
- **SC-8**: HTTPS required, HSTS with 1-year max-age
- **SC-13**: FIPS 140-2 compliant cryptography (SQLCipher for encryption at rest)
- **SC-28**: Data at rest encryption required
- **AU-***: Comprehensive audit logging required
- **Session timeout**: 4-hour sliding expiration

### Deployment Constraints
- **No cloud services**: Cannot rely on external APIs or cloud storage
- **USB transfer**: Deployment packages transferred via physical media
- **Service account**: Runs as Windows Service with appropriate permissions
- **Port access**: Firewall configuration required for HTTPS (default 5001)

### Business Constraints
- **Compliance-first**: Security and compliance requirements override convenience
- **Evidence retention**: Must maintain audit trails and evidence files
- **Role separation**: Administrator vs. User roles with distinct permissions
- **Data integrity**: Critical compliance data must be protected from tampering

## External Dependencies

### Required Dependencies (Bundled)
- **Microsoft.AspNetCore.Identity.EntityFrameworkCore** (8.0.11) - Authentication and authorization
- **Microsoft.EntityFrameworkCore.Sqlite.Core** (8.0.11) - SQLite ORM
- **SQLitePCLRaw.bundle_e_sqlcipher** (2.1.10) - Encrypted SQLite (STIG SC-28)
- **Microsoft.EntityFrameworkCore.Tools** (8.0.11) - Migration tooling
- **Microsoft.Extensions.Hosting.WindowsServices** (8.0.1) - Windows Service support
- **System.DirectoryServices** (8.0.0) - Active Directory integration
- **System.DirectoryServices.AccountManagement** (8.0.0) - AD account management
- **System.DirectoryServices.Protocols** (8.0.0) - LDAP protocols
- **Microsoft.Windows.Compatibility** (8.0.0) - Windows-specific APIs

### Optional External Systems
- **Active Directory**: Optional LDAP integration for authentication
  - Configurable in `appsettings.json`
  - Supports group-to-role mapping
  - Local fallback available
  - Not required for operation

### File Dependencies
- **STIG Benchmarks**: XCCDF files imported from DISA (user-provided)
- **CCI Library**: XML file from DISA (user-provided)
- **Scan Results**: XCCDF scan results from STIG Viewer or scanning tools (user-provided)

### No External Services
- **No internet required**: All functionality works offline
- **No cloud dependencies**: Data stored locally in SQLite
- **No external APIs**: Self-contained application
- **No license servers**: No activation or licensing checks
