using System.Text.RegularExpressions;

namespace Compliance_Tracker.Services.Validators;

/// <summary>
/// STIG SI-10 & CWE-90: LDAP Input Validation
/// Implements defense-in-depth input validation for LDAP queries
/// following OWASP LDAP Injection Prevention guidelines
/// </summary>
public static class LdapInputValidator
{
    // OWASP Best Practice: Accept known good (allowlist validation)
    // Valid email format: alphanumeric, dots, hyphens, underscores, @ symbol
    private static readonly Regex EmailAllowlistPattern = new Regex(
        @"^[a-zA-Z0-9._-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100)
    );

    // Valid username format: alphanumeric, dots, hyphens, underscores only
    private static readonly Regex UsernameAllowlistPattern = new Regex(
        @"^[a-zA-Z0-9._-]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100)
    );

    // LDAP-specific dangerous characters that should NEVER appear in usernames
    private static readonly char[] DangerousLdapCharacters = new[]
    {
        '*',   // Wildcard
        '(',   // Filter start
        ')',   // Filter end
        '\\',  // Escape character
        '\0',  // Null terminator
        '/',   // Path separator
        '#',   // Comment
        '+',   // Distinguished Name separator
        '<',   // Less than
        '>',   // Greater than
        ';',   // Semicolon
        '"',   // Quote
        '=',   // Equals (filter operator)
        ',',   // Comma (DN separator)
        '|',   // OR operator
        '&',   // AND operator
        '!',   // NOT operator
        '~',   // Approximate match
    };

    /// <summary>
    /// Validates email input using allowlist pattern before LDAP authentication
    /// OWASP Best Practice: "Accept known good" validation
    /// </summary>
    /// <param name="email">Email address to validate</param>
    /// <returns>Validation result with sanitized value or error message</returns>
    public static LdapInputValidationResult ValidateEmailForLdap(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return LdapInputValidationResult.Failure("Email address cannot be empty");
        }

        // Length validation (prevent buffer overflow attempts)
        if (email.Length > 254) // RFC 5321 maximum email length
        {
            return LdapInputValidationResult.Failure("Email address exceeds maximum length (254 characters)");
        }

        // Check for dangerous LDAP characters (defense-in-depth)
        var dangerousChars = email.Where(c => DangerousLdapCharacters.Contains(c)).ToList();
        if (dangerousChars.Any())
        {
            return LdapInputValidationResult.Failure(
                $"Email contains invalid characters: {string.Join(", ", dangerousChars.Distinct())}",
                isPotentialInjection: true
            );
        }

        // Check for control characters (ASCII 0-31, 127)
        if (email.Any(c => char.IsControl(c)))
        {
            return LdapInputValidationResult.Failure(
                "Email contains control characters",
                isPotentialInjection: true
            );
        }

        // Allowlist validation: Must match valid email pattern
        if (!EmailAllowlistPattern.IsMatch(email))
        {
            return LdapInputValidationResult.Failure(
                "Email format is invalid. Only alphanumeric characters, dots, hyphens, and underscores are allowed.",
                isPotentialInjection: true
            );
        }

        // Extract username part for additional validation
        var atIndex = email.IndexOf('@');
        if (atIndex > 0)
        {
            var username = email.Substring(0, atIndex);

            // Additional username-specific validation
            if (username.Length > 64) // Typical username limit
            {
                return LdapInputValidationResult.Failure("Username portion exceeds maximum length (64 characters)");
            }
        }

        return LdapInputValidationResult.Success(email);
    }

    /// <summary>
    /// Validates username input using allowlist pattern before LDAP operations
    /// </summary>
    /// <param name="username">Username to validate</param>
    /// <returns>Validation result with sanitized value or error message</returns>
    public static LdapInputValidationResult ValidateUsernameForLdap(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return LdapInputValidationResult.Failure("Username cannot be empty");
        }

        // Length validation
        if (username.Length > 64) // Typical LDAP username limit
        {
            return LdapInputValidationResult.Failure("Username exceeds maximum length (64 characters)");
        }

        if (username.Length < 2)
        {
            return LdapInputValidationResult.Failure("Username must be at least 2 characters");
        }

        // Check for dangerous LDAP characters
        var dangerousChars = username.Where(c => DangerousLdapCharacters.Contains(c)).ToList();
        if (dangerousChars.Any())
        {
            return LdapInputValidationResult.Failure(
                $"Username contains invalid characters: {string.Join(", ", dangerousChars.Distinct())}",
                isPotentialInjection: true
            );
        }

        // Check for control characters
        if (username.Any(c => char.IsControl(c)))
        {
            return LdapInputValidationResult.Failure(
                "Username contains control characters",
                isPotentialInjection: true
            );
        }

        // Allowlist validation: Only alphanumeric, dots, hyphens, underscores
        if (!UsernameAllowlistPattern.IsMatch(username))
        {
            return LdapInputValidationResult.Failure(
                "Username format is invalid. Only alphanumeric characters, dots, hyphens, and underscores are allowed.",
                isPotentialInjection: true
            );
        }

        // Check for suspicious patterns
        if (username.Contains("..") || username.StartsWith(".") || username.EndsWith("."))
        {
            return LdapInputValidationResult.Failure(
                "Username contains invalid dot patterns",
                isPotentialInjection: true
            );
        }

        return LdapInputValidationResult.Success(username);
    }

    /// <summary>
    /// Checks if input contains patterns commonly used in LDAP injection attacks
    /// </summary>
    public static bool ContainsSuspiciousLdapPatterns(string input)
    {
        if (string.IsNullOrEmpty(input))
            return false;

        // Common LDAP injection patterns
        var suspiciousPatterns = new[]
        {
            "*)(",           // Wildcard with filter manipulation
            "*)(|",          // OR operator injection
            "*)(objectClass=*)", // Common enumeration attempt
            "admin*",        // Admin enumeration
            "*)(uid=*)",     // UID enumeration
            "*)(cn=*)",      // CN enumeration
            "\\*",           // Escaped wildcard
        };

        return suspiciousPatterns.Any(pattern =>
            input.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Result of LDAP input validation
/// </summary>
public class LdapInputValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public string? SanitizedValue { get; init; }
    public bool IsPotentialInjectionAttempt { get; init; }

    public static LdapInputValidationResult Success(string sanitizedValue)
    {
        return new LdapInputValidationResult
        {
            IsValid = true,
            SanitizedValue = sanitizedValue,
            IsPotentialInjectionAttempt = false
        };
    }

    public static LdapInputValidationResult Failure(string errorMessage, bool isPotentialInjection = false)
    {
        return new LdapInputValidationResult
        {
            IsValid = false,
            ErrorMessage = errorMessage,
            IsPotentialInjectionAttempt = isPotentialInjection
        };
    }
}
