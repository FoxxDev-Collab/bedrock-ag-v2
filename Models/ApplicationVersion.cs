using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class ApplicationVersion
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    [Display(Name = "Version")]
    public string Version { get; set; } = string.Empty;

    [Display(Name = "Deployed Date")]
    public DateTime DeployedDate { get; set; } = DateTime.UtcNow;

    [StringLength(256)]
    [Display(Name = "Deployed By")]
    public string? DeployedBy { get; set; }

    [StringLength(255)]
    [Display(Name = "Migration Version")]
    public string? MigrationVersion { get; set; }

    [StringLength(2000)]
    [Display(Name = "Release Notes")]
    public string? ReleaseNotes { get; set; }

    [Display(Name = "Is Current Version")]
    public bool IsCurrent { get; set; }

    [StringLength(100)]
    [Display(Name = "Build Number")]
    public string? BuildNumber { get; set; }

    [Display(Name = "Installation Type")]
    public InstallationType InstallationType { get; set; } = InstallationType.IIS;
}

public enum InstallationType
{
    [Display(Name = "IIS")]
    IIS,
    [Display(Name = "Windows Service")]
    WindowsService,
    [Display(Name = "Docker")]
    Docker
}
