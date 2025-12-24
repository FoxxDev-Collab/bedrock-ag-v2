using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class ActiveDirectoryConfigViewModel
{
    [Display(Name = "Enable Active Directory")]
    public bool Enabled { get; set; }

    [Display(Name = "LDAP Server")]
    [Required(ErrorMessage = "LDAP Server is required when AD is enabled")]
    public string? LdapServer { get; set; }

    [Display(Name = "LDAP Port")]
    [Range(1, 65535, ErrorMessage = "Port must be between 1 and 65535")]
    public int LdapPort { get; set; } = 636;

    [Display(Name = "Use SSL/TLS (LDAPS)")]
    public bool UseSsl { get; set; } = true;

    [Display(Name = "Domain")]
    [Required(ErrorMessage = "Domain is required when AD is enabled")]
    public string? Domain { get; set; }

    [Display(Name = "Base DN")]
    [Required(ErrorMessage = "Base DN is required when AD is enabled")]
    public string? BaseDN { get; set; }

    [Display(Name = "Service Account Username")]
    public string? ServiceAccountUsername { get; set; }

    [Display(Name = "Service Account Password")]
    [DataType(DataType.Password)]
    public string? ServiceAccountPassword { get; set; }

    [Display(Name = "Confirm Password")]
    [DataType(DataType.Password)]
    [Compare("ServiceAccountPassword", ErrorMessage = "Passwords do not match")]
    public string? ConfirmPassword { get; set; }

    [Display(Name = "User Search Filter")]
    public string UserSearchFilter { get; set; } = "(&(objectClass=user)(sAMAccountName={0}))";

    [Display(Name = "Group Search Filter")]
    public string GroupSearchFilter { get; set; } = "(&(objectClass=group)(cn={0}))";

    [Display(Name = "Auto-Provision Users")]
    public bool AutoProvisionUsers { get; set; } = true;

    [Display(Name = "Sync User Details on Login")]
    public bool SyncUserDetailsOnLogin { get; set; } = true;

    [Display(Name = "Allow Local Fallback")]
    public bool AllowLocalFallback { get; set; } = true;

    [Display(Name = "Timeout (seconds)")]
    [Range(5, 300, ErrorMessage = "Timeout must be between 5 and 300 seconds")]
    public int TimeoutSeconds { get; set; } = 30;

    [Display(Name = "Default Role")]
    public string DefaultRole { get; set; } = "User";

    // Group role mappings as string for simple editing
    [Display(Name = "Group Role Mappings (JSON)")]
    public string? GroupRoleMappingsJson { get; set; }

    [Display(Name = "Allowed Groups (comma-separated)")]
    public string? AllowedGroupsString { get; set; }

    // Connection test result
    public string? TestResult { get; set; }
    public bool? TestSuccess { get; set; }

    public static ActiveDirectoryConfigViewModel FromSettings(ActiveDirectorySettings settings)
    {
        return new ActiveDirectoryConfigViewModel
        {
            Enabled = settings.Enabled,
            LdapServer = settings.LdapServer,
            LdapPort = settings.LdapPort,
            UseSsl = settings.UseSsl,
            Domain = settings.Domain,
            BaseDN = settings.BaseDN,
            ServiceAccountUsername = settings.ServiceAccountUsername,
            ServiceAccountPassword = settings.ServiceAccountPassword,
            UserSearchFilter = settings.UserSearchFilter,
            GroupSearchFilter = settings.GroupSearchFilter,
            AutoProvisionUsers = settings.AutoProvisionUsers,
            SyncUserDetailsOnLogin = settings.SyncUserDetailsOnLogin,
            AllowLocalFallback = settings.AllowLocalFallback,
            TimeoutSeconds = settings.TimeoutSeconds,
            DefaultRole = settings.DefaultRole,
            GroupRoleMappingsJson = System.Text.Json.JsonSerializer.Serialize(settings.GroupRoleMappings, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }),
            AllowedGroupsString = string.Join(", ", settings.AllowedGroups)
        };
    }

    public ActiveDirectorySettings ToSettings()
    {
        var settings = new ActiveDirectorySettings
        {
            Enabled = Enabled,
            LdapServer = LdapServer,
            LdapPort = LdapPort,
            UseSsl = UseSsl,
            Domain = Domain,
            BaseDN = BaseDN,
            ServiceAccountUsername = ServiceAccountUsername,
            ServiceAccountPassword = ServiceAccountPassword,
            UserSearchFilter = UserSearchFilter,
            GroupSearchFilter = GroupSearchFilter,
            AutoProvisionUsers = AutoProvisionUsers,
            SyncUserDetailsOnLogin = SyncUserDetailsOnLogin,
            AllowLocalFallback = AllowLocalFallback,
            TimeoutSeconds = TimeoutSeconds,
            DefaultRole = DefaultRole
        };

        // Parse group role mappings JSON
        if (!string.IsNullOrWhiteSpace(GroupRoleMappingsJson))
        {
            try
            {
                var mappings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(GroupRoleMappingsJson);
                if (mappings != null)
                {
                    settings.GroupRoleMappings = mappings;
                }
            }
            catch
            {
                // Keep default empty dictionary
            }
        }

        // Parse allowed groups
        if (!string.IsNullOrWhiteSpace(AllowedGroupsString))
        {
            settings.AllowedGroups = AllowedGroupsString
                .Split(',')
                .Select(g => g.Trim())
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .ToList();
        }

        return settings;
    }
}
