namespace Compliance_Tracker.Models;

public class ActiveDirectorySettings
{
    /// <summary>
    /// Enable or disable Active Directory authentication
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// LDAP server address (e.g., "ldap://dc.example.com" or "dc.example.com")
    /// </summary>
    public string? LdapServer { get; set; }

    /// <summary>
    /// LDAP port (default: 389 for LDAP, 636 for LDAPS)
    /// </summary>
    public int LdapPort { get; set; } = 389;

    /// <summary>
    /// Use LDAPS (LDAP over SSL)
    /// </summary>
    public bool UseSsl { get; set; } = true;

    /// <summary>
    /// Domain name (e.g., "CONTOSO" or "contoso.com")
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Base Distinguished Name for LDAP searches (e.g., "DC=contoso,DC=com")
    /// </summary>
    public string? BaseDN { get; set; }

    /// <summary>
    /// Service account username for LDAP bind (optional, uses current process identity if not specified)
    /// Format: "username" or "DOMAIN\\username" or "username@domain.com"
    /// </summary>
    public string? ServiceAccountUsername { get; set; }

    /// <summary>
    /// Service account password for LDAP bind (optional)
    /// </summary>
    public string? ServiceAccountPassword { get; set; }

    /// <summary>
    /// Search filter for finding users (e.g., "(&(objectClass=user)(sAMAccountName={0}))")
    /// {0} will be replaced with the username
    /// </summary>
    public string UserSearchFilter { get; set; } = "(&(objectClass=user)(sAMAccountName={0}))";

    /// <summary>
    /// Search filter for finding groups (e.g., "(&(objectClass=group)(cn={0}))")
    /// {0} will be replaced with the group name
    /// </summary>
    public string GroupSearchFilter { get; set; } = "(&(objectClass=group)(cn={0}))";

    /// <summary>
    /// Automatically create local user accounts for AD users on first login
    /// </summary>
    public bool AutoProvisionUsers { get; set; } = true;

    /// <summary>
    /// Sync user details (name, email) from AD on each login
    /// </summary>
    public bool SyncUserDetailsOnLogin { get; set; } = true;

    /// <summary>
    /// Allow fallback to local authentication if AD is unavailable
    /// </summary>
    public bool AllowLocalFallback { get; set; } = true;

    /// <summary>
    /// Timeout for LDAP operations in seconds
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// AD group to application role mappings
    /// Key: AD Group Name (e.g., "Domain Admins", "Security Officers")
    /// Value: Application Role (e.g., "Administrator", "User")
    /// </summary>
    public Dictionary<string, string> GroupRoleMappings { get; set; } = new();

    /// <summary>
    /// Default role for AD users when no group mapping matches
    /// </summary>
    public string DefaultRole { get; set; } = "User";

    /// <summary>
    /// Restrict login to users who are members of specific AD groups
    /// If empty, all AD users can login (subject to AutoProvisionUsers setting)
    /// </summary>
    public List<string> AllowedGroups { get; set; } = new();

    /// <summary>
    /// Validate the configuration
    /// </summary>
    public bool IsValid()
    {
        if (!Enabled)
            return true;

        return !string.IsNullOrWhiteSpace(LdapServer)
            && !string.IsNullOrWhiteSpace(Domain)
            && !string.IsNullOrWhiteSpace(BaseDN)
            && IsValidBaseDN(BaseDN)
            && IsValidSearchFilter(UserSearchFilter)
            && IsValidSearchFilter(GroupSearchFilter);
    }

    /// <summary>
    /// STIG IA-5(1) & CWE-90: Validate BaseDN format to prevent LDAP injection
    /// Ensures BaseDN follows proper LDAP Distinguished Name format
    /// </summary>
    private bool IsValidBaseDN(string? baseDn)
    {
        if (string.IsNullOrWhiteSpace(baseDn))
            return false;

        // BaseDN should follow the format: DC=example,DC=com or CN=Users,DC=example,DC=com
        // Allow letters, numbers, spaces, hyphens, and specific LDAP DN components
        var allowedPattern = @"^(CN|OU|DC)=[^,]+(,(CN|OU|DC)=[^,]+)*$";

        if (!System.Text.RegularExpressions.Regex.IsMatch(baseDn, allowedPattern,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return false;

        // Check for LDAP injection characters that should never appear in a valid DN
        var dangerousChars = new[] { '*', '(', ')', '\\', '|', '&', '!', '~', '<', '>', '=' };

        // Split by comma and validate each component
        var components = baseDn.Split(',');
        foreach (var component in components)
        {
            var parts = component.Trim().Split('=', 2);
            if (parts.Length != 2)
                return false;

            var attributeType = parts[0].Trim().ToUpperInvariant();
            var attributeValue = parts[1].Trim();

            // Validate attribute type (only allow standard LDAP DN components)
            if (attributeType != "CN" && attributeType != "OU" && attributeType != "DC")
                return false;

            // Validate attribute value doesn't contain injection characters
            // Allow '=' in the value part as it's valid in DNs
            var valueChars = new[] { '*', '(', ')', '\\', '|', '&', '!', '~', '<', '>' };
            if (valueChars.Any(c => attributeValue.Contains(c)))
                return false;
        }

        return true;
    }

    /// <summary>
    /// STIG IA-5(1) & CWE-90: Validate LDAP search filter format to prevent LDAP injection
    /// Ensures search filter has proper structure and single placeholder
    /// </summary>
    private bool IsValidSearchFilter(string? searchFilter)
    {
        if (string.IsNullOrWhiteSpace(searchFilter))
            return false;

        // Filter must contain exactly one {0} placeholder
        var placeholderCount = System.Text.RegularExpressions.Regex.Matches(searchFilter, @"\{0\}").Count;
        if (placeholderCount != 1)
            return false;

        // Must start with '(' and end with ')'
        if (!searchFilter.TrimStart().StartsWith('(') || !searchFilter.TrimEnd().EndsWith(')'))
            return false;

        // Check for balanced parentheses (basic LDAP filter syntax validation)
        int depth = 0;
        foreach (char c in searchFilter)
        {
            if (c == '(') depth++;
            if (c == ')') depth--;
            if (depth < 0) return false; // More closing than opening
        }
        if (depth != 0) return false; // Unbalanced parentheses

        // Ensure no additional format placeholders beyond {0}
        if (System.Text.RegularExpressions.Regex.IsMatch(searchFilter, @"\{[1-9]\}"))
            return false;

        // Filter should follow basic LDAP filter syntax
        // Valid examples: (&(objectClass=user)(sAMAccountName={0}))
        //                (sAMAccountName={0})
        var validFilterPattern = @"^(\((&|\||\!)?\(?([\w\-]+)(=|<=|>=|~=)([^\)]*)\)?)+\))+$";

        // Temporarily replace {0} with a dummy value for validation
        var filterForValidation = searchFilter.Replace("{0}", "dummy");

        return System.Text.RegularExpressions.Regex.IsMatch(filterForValidation, validFilterPattern);
    }
}
