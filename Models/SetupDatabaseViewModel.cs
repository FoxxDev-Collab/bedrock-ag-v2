using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class SetupDatabaseViewModel
{
    [Display(Name = "Database Provider")]
    public string Provider { get; set; } = "SQLite";

    // SQL Server fields
    [Display(Name = "Server")]
    public string Server { get; set; } = ".\\SQLEXPRESS";

    [Display(Name = "Database Name")]
    public string DatabaseName { get; set; } = "BedrockAG";

    [Display(Name = "Authentication Type")]
    public string AuthType { get; set; } = "Windows";

    [Display(Name = "Username")]
    public string? Username { get; set; }

    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Display(Name = "Trust Server Certificate")]
    public bool TrustServerCertificate { get; set; } = true;

    // SQLite fields
    [Display(Name = "Database File Path")]
    public string DatabasePath { get; set; } = "bedrock.db";

    public string BuildConnectionString()
    {
        if (Provider == "SQLite")
        {
            return $"Data Source={DatabasePath}";
        }

        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = DatabaseName,
            TrustServerCertificate = TrustServerCertificate
        };

        if (AuthType == "SQL")
        {
            builder.IntegratedSecurity = false;
            builder.UserID = Username;
            builder.Password = Password;
        }
        else
        {
            builder.IntegratedSecurity = true;
        }

        return builder.ConnectionString;
    }

    public string BuildMasterConnectionString()
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = "master",
            TrustServerCertificate = TrustServerCertificate
        };

        if (AuthType == "SQL")
        {
            builder.IntegratedSecurity = false;
            builder.UserID = Username;
            builder.Password = Password;
        }
        else
        {
            builder.IntegratedSecurity = true;
        }

        return builder.ConnectionString;
    }
}

public class SetupAdminViewModel
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters")]
    public string Username { get; set; } = "admin";

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters")]
    [DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{12,}$",
        ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, one number, and one special character")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm password is required")]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "First Name")]
    public string? FirstName { get; set; }

    [StringLength(100)]
    [Display(Name = "Last Name")]
    public string? LastName { get; set; }
}

public class MigrationInfo
{
    public string Version { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsApplied { get; set; }
    public DateTime? AppliedDate { get; set; }
}

public class MigrationProgressViewModel
{
    public List<MigrationInfo> Migrations { get; set; } = new();
    public int TotalMigrations { get; set; }
    public int AppliedMigrations { get; set; }
    public bool IsComplete { get; set; }
    public string? ErrorMessage { get; set; }
}

public class SetupStatus
{
    public bool IsComplete { get; set; }
    public bool DatabaseConfigured { get; set; }
    public bool MigrationsApplied { get; set; }
    public bool AdminCreated { get; set; }
    public string? ConnectionString { get; set; }
    public string Provider { get; set; } = "SQLite";
}

public class ResetDatabaseRequest
{
    public string MasterConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}
