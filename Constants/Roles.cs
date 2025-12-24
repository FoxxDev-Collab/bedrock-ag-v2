namespace Compliance_Tracker.Constants;

public static class Roles
{
    public const string Admin = "Admin";
    public const string ISSM = "ISSM";
    public const string ISSO = "ISSO";
    public const string SystemAdmin = "System Admin";
    public const string Auditor = "Auditor";
    public const string Engineer = "Engineer";

    public static readonly string[] AllRoles = new[]
    {
        Admin,
        ISSM,
        ISSO,
        SystemAdmin,
        Auditor,
        Engineer
    };

    /// <summary>
    /// Roles that can perform write operations on compliance data (POAMs, ConMon, etc.)
    /// Excludes Auditor (read-only) and Engineer (team/tasks only)
    /// </summary>
    public const string ComplianceWriteRoles = $"{Admin},{ISSM},{ISSO}";

    /// <summary>
    /// Roles that can manage sites, assets, and software inventory
    /// </summary>
    public const string AssetManagementRoles = $"{Admin},{ISSM},{ISSO}";

    /// <summary>
    /// Roles that can upload and manage evidence/documents
    /// </summary>
    public const string EvidenceManagementRoles = $"{Admin},{ISSM},{ISSO}";

    /// <summary>
    /// Roles that can view audit center (Auditor included but read-only)
    /// </summary>
    public const string AuditViewRoles = $"{Admin},{ISSM},{ISSO},{Auditor}";

    /// <summary>
    /// Roles that can write to audit center (Auditor excluded)
    /// </summary>
    public const string AuditWriteRoles = $"{Admin},{ISSM},{ISSO}";

    /// <summary>
    /// Roles that can create/edit tasks and work items
    /// Engineer included for team task management
    /// </summary>
    public const string TaskManagementRoles = $"{Admin},{ISSM},{ISSO},{Engineer}";

    /// <summary>
    /// Read-only roles that can view compliance data but not modify it
    /// </summary>
    public const string ReadOnlyRoles = $"{Auditor},{Engineer}";

    /// <summary>
    /// All operational roles (excludes read-only roles)
    /// </summary>
    public const string OperationalRoles = $"{Admin},{ISSM},{ISSO}";
}
