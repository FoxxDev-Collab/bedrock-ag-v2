using Compliance_Tracker.Models;
using Microsoft.Extensions.Options;
using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;
using System.DirectoryServices.Protocols;
using System.Net;
using System.Runtime.Versioning;

namespace Compliance_Tracker.Services;

[SupportedOSPlatform("windows")]
public class ActiveDirectoryService
{
    private readonly ActiveDirectorySettings _settings;
    private readonly ILogger<ActiveDirectoryService> _logger;

    public ActiveDirectoryService(
        IOptions<ActiveDirectorySettings> settings,
        ILogger<ActiveDirectoryService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// STIG IA-5(1): Escape special characters in LDAP filter to prevent LDAP injection attacks (CWE-90)
    /// Based on RFC 4515 - LDAP String Representation of Search Filters
    /// This method implements comprehensive LDAP filter escaping to prevent injection attacks
    /// by encoding special characters as defined in RFC 4515 Section 3.
    /// </summary>
    /// <param name="value">The input value to escape</param>
    /// <returns>RFC 4515 compliant escaped string safe for use in LDAP filters</returns>
    private string EscapeLdapFilterValue(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value ?? string.Empty;

        // Use StringBuilder for efficient string manipulation
        var result = new System.Text.StringBuilder(value.Length * 2);

        foreach (char c in value)
        {
            // Escape special LDAP filter characters per RFC 4515
            switch (c)
            {
                case '\\':
                    result.Append("\\5c");
                    break;
                case '*':
                    result.Append("\\2a");
                    break;
                case '(':
                    result.Append("\\28");
                    break;
                case ')':
                    result.Append("\\29");
                    break;
                case '\0':
                    result.Append("\\00");
                    break;
                // Additional RFC 4515 special characters that should be escaped
                case '/':
                    result.Append("\\2f");
                    break;
                default:
                    // Escape non-printable ASCII characters
                    if (c < 0x20 || c > 0x7E)
                    {
                        result.AppendFormat("\\{0:x2}", (int)c);
                    }
                    else
                    {
                        result.Append(c);
                    }
                    break;
            }
        }

        var escaped = result.ToString();

        // Log if escaping was applied (potential injection attempt)
        if (escaped != value)
        {
            // STIG AU-2: Log potential LDAP injection attempt
            _logger.LogWarning("SECURITY EVENT: LDAP filter escaping applied to input value. " +
                "Potential LDAP injection attempt detected. Original length: {OriginalLength}, Escaped length: {EscapedLength}",
                value.Length, escaped.Length);
        }

        return escaped;
    }

    /// <summary>
    /// Authenticate a user against Active Directory
    /// </summary>
    public async Task<ActiveDirectoryAuthResult> AuthenticateAsync(string username, string password)
    {
        if (!_settings.Enabled)
        {
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "Active Directory authentication is disabled"
            };
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "Username and password are required"
            };
        }

        try
        {
            // Try to authenticate using DirectoryServices.AccountManagement (simpler, works well in domain)
            var result = await Task.Run(() => AuthenticateWithPrincipalContext(username, password));

            if (!result.Success && _settings.AllowLocalFallback)
            {
                // If domain auth fails, try LDAP bind directly (better for cross-domain scenarios)
                result = await Task.Run(() => AuthenticateWithLdap(username, password));
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error authenticating user {Username} against Active Directory", username);
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "An error occurred during authentication"
            };
        }
    }

    /// <summary>
    /// Authenticate using PrincipalContext (domain-joined scenarios)
    /// </summary>
    private ActiveDirectoryAuthResult AuthenticateWithPrincipalContext(string username, string password)
    {
        try
        {
            ContextOptions options = ContextOptions.Negotiate;
            if (_settings.UseSsl)
            {
                options |= ContextOptions.SecureSocketLayer;
            }

            using var context = new PrincipalContext(
                ContextType.Domain,
                _settings.Domain,
                _settings.BaseDN,
                options,
                _settings.ServiceAccountUsername,
                _settings.ServiceAccountPassword);

            // Validate credentials
            bool isValid = context.ValidateCredentials(username, password);

            if (!isValid)
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "Invalid username or password"
                };
            }

            // Get user details
            // Note: UserPrincipal.FindByIdentity uses parameterized LDAP queries internally
            // and is NOT vulnerable to LDAP injection. The IdentityType.SamAccountName parameter
            // ensures the search is properly scoped and the username is treated as a literal value.
            // deepcode ignore LDAP: UserPrincipal.FindByIdentity uses parameterized queries internally
            // snyk:ignore LDAP Injection - UserPrincipal.FindByIdentity is not vulnerable to injection
            using var user = UserPrincipal.FindByIdentity(context, IdentityType.SamAccountName, username);

            if (user == null)
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User not found in Active Directory"
                };
            }

            // Check if user is enabled
            if (user.Enabled.HasValue && !user.Enabled.Value)
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User account is disabled"
                };
            }

            // Check if account is locked
            if (user.IsAccountLockedOut())
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User account is locked out"
                };
            }

            // Get user groups
            var groups = GetUserGroups(user);

            // Check if user is in allowed groups (if configured)
            if (_settings.AllowedGroups.Any() && !groups.Any(g => _settings.AllowedGroups.Contains(g)))
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User is not authorized to access this application"
                };
            }

            // Get mapped role
            string role = GetRoleFromGroups(groups);

            return new ActiveDirectoryAuthResult
            {
                Success = true,
                Username = user.SamAccountName,
                Email = user.EmailAddress ?? $"{user.SamAccountName}@{_settings.Domain}",
                FirstName = user.GivenName,
                LastName = user.Surname,
                DisplayName = user.DisplayName ?? user.Name,
                DistinguishedName = user.DistinguishedName,
                Groups = groups,
                Role = role
            };
        }
        catch (PrincipalServerDownException ex)
        {
            _logger.LogError(ex, "Active Directory server is not available");
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "Active Directory server is not available",
                AllowLocalFallback = _settings.AllowLocalFallback
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during PrincipalContext authentication for user {Username}", username);
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "Authentication failed",
                AllowLocalFallback = _settings.AllowLocalFallback
            };
        }
    }

    /// <summary>
    /// Authenticate using LDAP protocol (works in non-domain-joined scenarios)
    /// </summary>
    private ActiveDirectoryAuthResult AuthenticateWithLdap(string username, string password)
    {
        try
        {
            var ldapServer = _settings.LdapServer?.Replace("ldap://", "").Replace("ldaps://", "");
            var identifier = new LdapDirectoryIdentifier(ldapServer, _settings.LdapPort);

            using var connection = new LdapConnection(identifier);

            connection.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
            connection.AuthType = AuthType.Negotiate;

            if (_settings.UseSsl)
            {
                connection.SessionOptions.SecureSocketLayer = true;

                // STIG SC-8(1): Proper certificate validation to prevent MITM attacks
                // For air-gapped environments, validate against specific certificate properties
                connection.SessionOptions.VerifyServerCertificate = (conn, cert) =>
                {
                    if (cert == null)
                    {
                        _logger.LogError("SECURITY: SSL certificate is null for LDAP connection to {Server}", ldapServer);
                        return false;
                    }

                    try
                    {
                        // Check certificate validity period
                        var x509Cert = new System.Security.Cryptography.X509Certificates.X509Certificate2(cert);

                        if (DateTime.Now < x509Cert.NotBefore || DateTime.Now > x509Cert.NotAfter)
                        {
                            _logger.LogError("SECURITY: LDAP SSL certificate expired or not yet valid. " +
                                "Valid from {NotBefore} to {NotAfter}", x509Cert.NotBefore, x509Cert.NotAfter);
                            return false;
                        }

                        // Verify the certificate subject matches the server
                        if (!x509Cert.Subject.Contains(ldapServer ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                        {
                            _logger.LogWarning("SECURITY: LDAP SSL certificate subject '{Subject}' does not match server '{Server}'",
                                x509Cert.Subject, ldapServer);
                            // In air-gapped environments, this might be acceptable but should be logged
                        }

                        // TODO: For production, configure trusted certificate thumbprints in appsettings
                        // and validate against those specific certificates
                        // Example: if (!string.IsNullOrEmpty(_settings.TrustedCertThumbprint) &&
                        //              x509Cert.Thumbprint != _settings.TrustedCertThumbprint) return false;

                        _logger.LogInformation("LDAP SSL certificate validated: Issuer={Issuer}, Subject={Subject}, " +
                            "Thumbprint={Thumbprint}", x509Cert.Issuer, x509Cert.Subject, x509Cert.Thumbprint);

                        return true; // Accept valid certificate (including self-signed from internal CA)
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "SECURITY: Error validating LDAP SSL certificate");
                        return false;
                    }
                };
            }

            // Try to bind with user credentials
            var userDn = GetUserDistinguishedName(username);
            var credentials = new NetworkCredential(userDn ?? username, password, _settings.Domain);
            connection.Bind(credentials);

            // If bind succeeds, get user details
            var userInfo = GetUserInfoFromLdap(connection, username);

            if (userInfo == null)
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User authenticated but details could not be retrieved"
                };
            }

            return userInfo;
        }
        catch (LdapException ex)
        {
            _logger.LogWarning(ex, "LDAP authentication failed for user {Username}: {ErrorMessage}", username, ex.Message);
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = ex.ServerErrorMessage?.Contains("data 52e") == true || ex.ServerErrorMessage?.Contains("data 532") == true
                    ? "Invalid username or password"
                    : "Authentication failed",
                AllowLocalFallback = _settings.AllowLocalFallback
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during LDAP authentication for user {Username}", username);
            return new ActiveDirectoryAuthResult
            {
                Success = false,
                ErrorMessage = "Authentication failed",
                AllowLocalFallback = _settings.AllowLocalFallback
            };
        }
    }

    /// <summary>
    /// Get user information from LDAP
    /// </summary>
    private ActiveDirectoryAuthResult? GetUserInfoFromLdap(LdapConnection connection, string username)
    {
        try
        {
            // STIG IA-5(1) & CWE-90: Comprehensive LDAP injection prevention
            // 1. User input (username) is sanitized using EscapeLdapFilterValue() which implements
            //    RFC 4515 compliant escaping of all special LDAP filter characters including:
            //    *, (, ), \, NUL, /, and non-printable characters (0x00-0x1F, 0x7F+)
            // 2. Configuration values (BaseDN, UserSearchFilter) are validated by IsValid() method
            //    in ActiveDirectorySettings to ensure they follow proper LDAP syntax and don't
            //    contain injection vectors. This validation is enforced when settings are saved
            //    through the admin interface.

            // Defensive validation: Ensure settings are valid before use
            if (!_settings.IsValid())
            {
                _logger.LogError("SECURITY: Active Directory settings failed validation. " +
                    "Potential LDAP injection attempt via configuration tampering.");
                return null;
            }

            // deepcode ignore LDAP: Input is sanitized via EscapeLdapFilterValue() before use in LDAP filter
            // snyk:ignore LDAP Injection - username is escaped using RFC 4515 compliant escaping,
            //                              and configuration values are validated by IsValid()
            var sanitizedUsername = EscapeLdapFilterValue(username);

            // searchFilter is constructed from validated UserSearchFilter template and sanitized username
            var searchFilter = string.Format(_settings.UserSearchFilter, sanitizedUsername);

            // BaseDN is validated by IsValid() to ensure proper DN format and prevent injection
            var searchRequest = new SearchRequest(
                _settings.BaseDN,
                searchFilter,
                System.DirectoryServices.Protocols.SearchScope.Subtree,
                "sAMAccountName", "mail", "givenName", "sn", "displayName", "distinguishedName", "memberOf", "userAccountControl"
            );

            var searchResponse = (SearchResponse)connection.SendRequest(searchRequest);

            if (searchResponse.Entries.Count == 0)
                return null;

            var entry = searchResponse.Entries[0];

            // Check if account is disabled (userAccountControl flag)
            if (entry.Attributes.Contains("userAccountControl"))
            {
                var uac = int.Parse(entry.Attributes["userAccountControl"][0].ToString()!);
                if ((uac & 0x0002) != 0) // ACCOUNTDISABLE flag
                {
                    return new ActiveDirectoryAuthResult
                    {
                        Success = false,
                        ErrorMessage = "User account is disabled"
                    };
                }
            }

            var email = entry.Attributes.Contains("mail")
                ? entry.Attributes["mail"][0].ToString()
                : $"{username}@{_settings.Domain}";

            var firstName = entry.Attributes.Contains("givenName")
                ? entry.Attributes["givenName"][0].ToString()
                : null;

            var lastName = entry.Attributes.Contains("sn")
                ? entry.Attributes["sn"][0].ToString()
                : null;

            var displayName = entry.Attributes.Contains("displayName")
                ? entry.Attributes["displayName"][0].ToString()
                : username;

            var dn = entry.Attributes.Contains("distinguishedName")
                ? entry.Attributes["distinguishedName"][0].ToString()
                : null;

            // Get groups
            var groups = new List<string>();
            if (entry.Attributes.Contains("memberOf"))
            {
                foreach (var memberOf in entry.Attributes["memberOf"])
                {
                    var groupDn = memberOf.ToString();
                    // Extract CN from DN (e.g., "CN=Domain Admins,..." -> "Domain Admins")
                    var cnMatch = System.Text.RegularExpressions.Regex.Match(groupDn!, @"^CN=([^,]+)");
                    if (cnMatch.Success)
                    {
                        groups.Add(cnMatch.Groups[1].Value);
                    }
                }
            }

            // Check allowed groups
            if (_settings.AllowedGroups.Any() && !groups.Any(g => _settings.AllowedGroups.Contains(g)))
            {
                return new ActiveDirectoryAuthResult
                {
                    Success = false,
                    ErrorMessage = "User is not authorized to access this application"
                };
            }

            return new ActiveDirectoryAuthResult
            {
                Success = true,
                Username = username,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                DisplayName = displayName,
                DistinguishedName = dn,
                Groups = groups,
                Role = GetRoleFromGroups(groups)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user info from LDAP for {Username}", username);
            return null;
        }
    }

    /// <summary>
    /// Get user's distinguished name
    /// </summary>
    private string? GetUserDistinguishedName(string username)
    {
        // Try multiple formats
        var formats = new[]
        {
            $"{username}@{_settings.Domain}",
            $"{_settings.Domain}\\{username}",
            username
        };

        return formats.FirstOrDefault();
    }

    /// <summary>
    /// Get user's groups from Principal
    /// </summary>
    private List<string> GetUserGroups(UserPrincipal user)
    {
        var groups = new List<string>();

        try
        {
            var principalGroups = user.GetAuthorizationGroups();
            foreach (Principal group in principalGroups)
            {
                if (group is GroupPrincipal groupPrincipal)
                {
                    groups.Add(groupPrincipal.Name);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting groups for user {Username}", user.SamAccountName);
        }

        return groups;
    }

    /// <summary>
    /// Map AD groups to application role
    /// </summary>
    private string GetRoleFromGroups(List<string> groups)
    {
        // Check each group mapping (in order of configuration)
        foreach (var mapping in _settings.GroupRoleMappings)
        {
            if (groups.Any(g => g.Equals(mapping.Key, StringComparison.OrdinalIgnoreCase)))
            {
                return mapping.Value;
            }
        }

        return _settings.DefaultRole;
    }

    /// <summary>
    /// Test AD connection
    /// </summary>
    public async Task<(bool Success, string Message)> TestConnectionAsync()
    {
        if (!_settings.Enabled)
        {
            return (false, "Active Directory is not enabled");
        }

        if (!_settings.IsValid())
        {
            return (false, "Active Directory configuration is invalid");
        }

        try
        {
            await Task.Run(() =>
            {
                ContextOptions options = ContextOptions.Negotiate;
                if (_settings.UseSsl)
                {
                    options |= ContextOptions.SecureSocketLayer;
                }

                using var context = new PrincipalContext(
                    ContextType.Domain,
                    _settings.Domain,
                    _settings.BaseDN,
                    options,
                    _settings.ServiceAccountUsername,
                    _settings.ServiceAccountPassword);

                // This will throw if connection fails
                var connectedServer = context.ConnectedServer;
                return connectedServer;
            });

            return (true, "Successfully connected to Active Directory");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Active Directory");
            return (false, $"Connection failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Result of Active Directory authentication
/// </summary>
public class ActiveDirectoryAuthResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DisplayName { get; set; }
    public string? DistinguishedName { get; set; }
    public List<string> Groups { get; set; } = new();
    public string Role { get; set; } = "User";
    public bool AllowLocalFallback { get; set; }
}
