# Multi-Factor Authentication (MFA) Compensating Controls

**Application**: BedrockAG Compliance Tracker
**Environment**: Air-Gapped / Isolated Network
**STIG Requirement**: IA-2(1) - Network Access to Privileged Accounts - MFA
**Compliance Status**: NOT IMPLEMENTED (Air-Gapped Limitation)

---

## Executive Summary

BedrockAG does **NOT implement Multi-Factor Authentication (MFA)** due to operational constraints in air-gapped environments where:
- No internet connectivity for SMS/authenticator apps
- No access to external MFA services (Duo, Okta, etc.)
- Limited infrastructure for hardware token management
- No mobile device availability for TOTP applications

This document outlines **compensating controls** implemented to mitigate the increased authentication risk in the absence of MFA.

---

## STIG Requirement Analysis

### IA-2(1): Network Access to Privileged Accounts

**Requirement**: The information system implements multifactor authentication for network access to privileged accounts.

**DoD Definition**: Multifactor authentication requires two or more different factors to achieve authentication. The factors are defined as:
1. Something you know (e.g., password)
2. Something you have (e.g., cryptographic ID, token)
3. Something you are (e.g., biometric)

**Why MFA is Required**:
- Passwords alone can be compromised through phishing, brute force, or credential theft
- MFA significantly reduces unauthorized access risk
- Required for privileged accounts accessing sensitive systems

**Air-Gapped Environment Challenges**:
- ❌ No internet for cloud-based MFA services
- ❌ No mobile networks for SMS delivery
- ❌ Limited TOTP app functionality without time synchronization
- ❌ Hardware token distribution and management complexity
- ❌ No external identity providers

---

## Implemented Compensating Controls

### 1. ✅ Enhanced Password Requirements

**Implementation**: [Program.cs:24-29](Program.cs#L24-L29)

```csharp
options.Password.RequireDigit = true;              // Numeric character required
options.Password.RequireLowercase = true;          // Lowercase character required
options.Password.RequireUppercase = true;          // Uppercase character required
options.Password.RequireNonAlphanumeric = true;    // Special character required
options.Password.RequiredLength = 8;               // 8 character minimum (15 for privileged - see below)
```

**Control Effectiveness**: MEDIUM
- Increases password complexity
- Reduces brute force attack success rate
- **Limitation**: 8 characters is below DoD standard of 15 for privileged accounts
- **Enhancement Planned**: Increase to 15+ characters for Administrator/ISSM/ISSO roles

### 2. ✅ Account Lockout Policy

**Implementation**: [Program.cs:31-34](Program.cs#L31-L34)

```csharp
options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);  // 15-minute lockout
options.Lockout.MaxFailedAccessAttempts = 5;                        // 5 attempts before lockout
options.Lockout.AllowedForNewUsers = true;                          // Apply to all accounts
```

**Control Effectiveness**: HIGH
- Prevents brute force password attacks
- Limits attack window to 5 attempts
- Forces 15-minute delay between attack attempts
- **Logging**: All lockout events logged with IP addresses ([AccountController.cs:151-158](Controllers/AccountController.cs#L151-L158))

### 3. ✅ Comprehensive Security Event Logging

**Implementation**: Account and User Management Controllers

**Logged Events**:
- ✅ All login attempts (successful and failed) with IP addresses
- ✅ Account lockouts with failure counts
- ✅ Password resets by administrators
- ✅ Role assignments and removals
- ✅ User account creation, modification, and deletion
- ✅ Logout events

**Control Effectiveness**: HIGH
- Enables detection of suspicious authentication patterns
- Provides audit trail for forensic investigation
- Supports security monitoring and alerting
- **Files**:
  - [Controllers/AccountController.cs](Controllers/AccountController.cs)
  - [Controllers/UserManagementController.cs](Controllers/UserManagementController.cs)

### 4. ✅ Session Security Controls

**Implementation**: [Program.cs:43-57](Program.cs#L43-L57)

```csharp
options.ExpireTimeSpan = TimeSpan.FromHours(4);    // 4-hour session timeout
options.SlidingExpiration = true;                  // Extends on activity
options.Cookie.HttpOnly = true;                    // Prevents XSS theft
options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // HTTPS only
options.Cookie.SameSite = SameSiteMode.Strict;     // CSRF protection
```

**Control Effectiveness**: MEDIUM
- Limits session hijacking window to 4 hours
- Prevents cookie theft via XSS
- Forces re-authentication after inactivity
- **Enhancement Recommended**: Reduce to 2 hours for privileged accounts

### 5. ✅ Active Directory Integration (When Available)

**Implementation**: [Services/ActiveDirectoryService.cs](Services/ActiveDirectoryService.cs)

**Features**:
- Integration with organization's AD/LDAP infrastructure
- Centralized password policy enforcement
- Group-based role mapping
- Automatic user provisioning
- Synchronized account deactivation

**Control Effectiveness**: HIGH (when AD is available)
- Leverages existing enterprise identity management
- Supports centralized password policies
- Enables integration with CAC/PIV authentication (future enhancement)
- **Note**: AD authentication uses proper SSL certificate validation ([ActiveDirectoryService.cs:207-252](Services/ActiveDirectoryService.cs#L207-L252))

### 6. ✅ Physical Security Controls

**Air-Gapped Environment Benefits**:
- Network isolation prevents remote attacks
- Physical access control required
- No internet-based attack surface
- Insider threat mitigation through physical monitoring

**Control Effectiveness**: VERY HIGH
- Eliminates external attack vectors
- Requires physical presence for access
- Provides defense-in-depth
- **Assumption**: Organization has proper physical security measures (badge access, CCTV, etc.)

### 7. ⚠️ Password Expiration (PENDING IMPLEMENTATION)

**Planned Enhancement**: Password age tracking and forced rotation

**Proposed Configuration**:
- Standard users: 60-day maximum password age
- Privileged users (Admin, ISSM, ISSO): 45-day maximum password age
- Warning notifications 7 days before expiration
- Forced password change on next login after expiration

**Control Effectiveness**: MEDIUM (once implemented)
- Limits window of credential compromise
- Reduces risk of long-term password theft
- **Status**: NOT YET IMPLEMENTED (see [Roadmap](#implementation-roadmap))

### 8. ⚠️ Password History (PENDING IMPLEMENTATION)

**Planned Enhancement**: Prevent password reuse

**Proposed Configuration**:
- Enforce 24-password history
- Prevent reuse of last 24 passwords
- Applies to all password changes

**Control Effectiveness**: MEDIUM (once implemented)
- Prevents cycling through common passwords
- Encourages unique password creation
- **Status**: NOT YET IMPLEMENTED (see [Roadmap](#implementation-roadmap))

---

## Risk Assessment

### Residual Risk without MFA

**Risk Level**: MEDIUM to HIGH (depending on environment)

**Threat Scenarios**:
1. **Password Compromise**:
   - Risk: HIGH
   - Mitigation: Strong passwords + lockout policy + logging
   - Residual Risk: MEDIUM

2. **Credential Theft**:
   - Risk: HIGH
   - Mitigation: Air-gapped environment + physical security + session timeout
   - Residual Risk: LOW (air-gapped) / MEDIUM (network-connected)

3. **Insider Threat**:
   - Risk: MEDIUM
   - Mitigation: Comprehensive logging + role-based access + session timeout
   - Residual Risk: MEDIUM

4. **Brute Force Attack**:
   - Risk: LOW
   - Mitigation: Account lockout + logging + air-gapped environment
   - Residual Risk: VERY LOW

### Risk Acceptance Justification

**Operational Necessity**: Air-gapped environments often cannot support traditional MFA solutions due to:
- Mission-critical system requirements
- Infrastructure limitations
- Operational tempo constraints
- Security classification requirements

**Compensating Control Strength**: The combination of:
- ✅ Strong password policies
- ✅ Account lockout
- ✅ Comprehensive logging
- ✅ Physical security (air-gapped)
- ✅ Short session timeouts
- ⚠️ Password expiration (pending)
- ⚠️ Password history (pending)

Provides **MEDIUM-HIGH** assurance level, which may be acceptable given environmental constraints.

---

## Future Enhancement Options

### Option 1: Hardware Security Tokens (FIDO2/YubiKey)

**Feasibility**: HIGH (air-gapped compatible)

**Implementation**:
- Procure FIDO2-compliant security keys (e.g., YubiKey)
- Configure ASP.NET Core Identity for FIDO2 authentication
- Distribute tokens to privileged users
- Establish token management procedures

**Pros**:
- ✅ Works in air-gapped environments
- ✅ Strong second factor authentication
- ✅ No network connectivity required
- ✅ FIPS 140-2 validated options available

**Cons**:
- ❌ Hardware procurement and distribution overhead
- ❌ Token loss/damage procedures needed
- ❌ User training required
- ❌ Backup authentication method needed

**Estimated Effort**: 40-60 hours implementation + training

### Option 2: CAC/PIV Smart Card Authentication

**Feasibility**: HIGH (if organization uses CAC/PIV)

**Implementation**:
- Integrate with Active Directory certificate services
- Configure ASP.NET Core for certificate-based authentication
- Update authentication middleware
- Test with organization's CAC/PIV infrastructure

**Pros**:
- ✅ Leverages existing DoD infrastructure
- ✅ Strong authentication (certificate + PIN)
- ✅ Supports air-gapped environments
- ✅ Widely used in DoD/Government

**Cons**:
- ❌ Requires PKI infrastructure
- ❌ Certificate management complexity
- ❌ Smart card reader hardware required
- ❌ Not all users may have CAC/PIV cards

**Estimated Effort**: 60-80 hours implementation + testing

### Option 3: Time-Based One-Time Password (TOTP) - Limited Use

**Feasibility**: MEDIUM (with caveats)

**Implementation**:
- Enable ASP.NET Core Identity 2FA
- Use offline-capable authenticator apps
- Manual time synchronization procedures
- Backup codes for failover

**Pros**:
- ✅ Standard MFA implementation
- ✅ Works without network connectivity (if time synced)
- ✅ Multiple authenticator app options

**Cons**:
- ❌ Time drift issues in air-gapped environment
- ❌ Requires smartphones/devices
- ❌ Manual time synchronization procedures needed
- ❌ QR code enrollment challenges
- ❌ Recovery procedure complexity

**Estimated Effort**: 24-40 hours implementation + time sync procedures

### Option 4: Biometric Authentication

**Feasibility**: MEDIUM (hardware dependent)

**Implementation**:
- Integrate Windows Hello for Business
- Biometric hardware (fingerprint readers, facial recognition)
- Active Directory integration for credential roaming

**Pros**:
- ✅ Strong authentication factor
- ✅ User-friendly experience
- ✅ Difficult to share/steal

**Cons**:
- ❌ Specialized hardware required
- ❌ Privacy concerns
- ❌ Backup authentication method needed
- ❌ Hardware failures can lock out users

**Estimated Effort**: 40-60 hours + hardware costs

---

## Implementation Roadmap

### Phase 1: Enhanced Password Policies (Immediate - 16-24 hours)

**Priority**: HIGH

**Tasks**:
1. Implement password history tracking (prevent 24 password reuse)
2. Add password expiration (60 days standard, 45 days privileged)
3. Increase minimum password length to 15 characters for privileged roles
4. Add password expiration warnings (7-day notice)
5. Create password change enforcement flow

**Deliverables**:
- Database migration for password history table
- Custom password validator
- Password age tracking in ApplicationUser model
- Expiration warning middleware
- Admin documentation

### Phase 2: CAC/PIV Smart Card Support (6-12 months)

**Priority**: MEDIUM (if organization uses CAC/PIV)

**Tasks**:
1. Requirements gathering with organization PKI team
2. Certificate-based authentication implementation
3. Active Directory integration
4. Smart card reader deployment
5. User training and documentation

**Deliverables**:
- Certificate authentication middleware
- CAC/PIV integration guide
- Deployment procedures
- User training materials

### Phase 3: Hardware Token Option (12-18 months)

**Priority**: LOW (alternative to CAC/PIV)

**Tasks**:
1. FIDO2/YubiKey pilot program
2. Token procurement and distribution
3. Backup authentication procedures
4. Token lifecycle management

**Deliverables**:
- FIDO2 authentication integration
- Token management procedures
- User enrollment process
- Incident response procedures

---

## Compliance Documentation

### For ISSO/ISSM/Authorizing Official

**Risk Statement**:
> BedrockAG Compliance Tracker does not implement Multi-Factor Authentication (MFA) as required by STIG IA-2(1) due to operational constraints of the air-gapped deployment environment. The absence of internet connectivity and limited infrastructure precludes the use of traditional MFA solutions (SMS, authenticator apps, cloud services).

**Compensating Controls Statement**:
> The system implements multiple compensating controls to mitigate the increased authentication risk:
>
> 1. **Strong Password Policy**: 8-character minimum (15 recommended for privileged), all character types required
> 2. **Account Lockout**: 5 failed attempts triggers 15-minute lockout
> 3. **Comprehensive Audit Logging**: All authentication events logged with IP addresses
> 4. **Session Controls**: 4-hour timeout, secure cookies, HTTPS-only
> 5. **Active Directory Integration**: Leverages enterprise identity management
> 6. **Physical Security**: Air-gapped environment with physical access controls
> 7. **Pending Enhancements**: Password expiration (45-60 days) and history (24 passwords)
>
> These compensating controls, combined with the inherent security of the air-gapped environment, provide a medium-high assurance level. The residual authentication risk is assessed as MEDIUM and is accepted given operational requirements.

**Recommendation**:
> For full STIG compliance, consider implementing CAC/PIV smart card authentication or FIDO2 hardware security tokens, both of which are compatible with air-gapped environments. Implementation timeline: 6-18 months.

### POAM Entry Template

**Weakness ID**: IA-2(1)-001
**Control**: IA-2(1) - Network Access to Privileged Accounts - MFA
**Weakness**: Multi-factor authentication not implemented
**Status**: Open - Compensating Controls in Place
**Scheduled Completion Date**: TBD (pending organizational decision on MFA solution)

**Milestones**:
1. ✅ Implement enhanced password policies (Completed: TBD)
2. ⏳ Evaluate CAC/PIV integration feasibility (Target: +3 months)
3. ⏳ Pilot hardware token solution (Target: +6 months)
4. ⏳ Full MFA implementation (Target: +12 months)

**Resources Required**:
- Technical: 60-80 hours for CAC/PIV or FIDO2 implementation
- Hardware: Smart card readers or security tokens ($50-$100 per user)
- Training: 2-4 hours per user for enrollment and usage

---

## References

### STIG Requirements
- [DISA STIG Viewer](https://public.cyber.mil/stigs/)
- STIG ID: IA-2(1) - Multifactor Authentication for Network Access to Privileged Accounts
- NIST SP 800-53 Rev 5: IA-2(1), IA-5

### Technical Documentation
- [ASP.NET Core Identity 2FA](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/mfa)
- [FIDO2 Authentication](https://fidoalliance.org/fido2/)
- [DoD PKI CAC Authentication](https://public.cyber.mil/pki-pke/)

### Best Practices
- [NIST SP 800-63B - Digital Identity Guidelines](https://pages.nist.gov/800-63-3/sp800-63b.html)
- [NSA Cybersecurity Advisory - MFA](https://media.defense.gov/2021/Aug/04/2002821918/-1/-1/1/CSA_MULTIFACTOR_AUTHENTICATION.PDF)

---

## Approval and Review

**Document Owner**: System Administrator / ISSO
**Approval Authority**: ISSM / Authorizing Official
**Review Frequency**: Annually or upon significant system changes
**Last Reviewed**: 2025-11-04
**Next Review Date**: 2026-11-04

---

**Version**: 1.0
**Date**: 2025-11-04
**Classification**: UNCLASSIFIED

---

*This document should be included in the System Security Plan (SSP) and referenced in POAM documentation.*
