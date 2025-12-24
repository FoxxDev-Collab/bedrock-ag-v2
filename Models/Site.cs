using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class Site
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Site name is required")]
    [StringLength(100, ErrorMessage = "Site name cannot exceed 100 characters")]
    [Display(Name = "Site Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Location is required")]
    [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters")]
    public string Location { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    public string? Description { get; set; }

    [Display(Name = "Created Date")]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Last Modified")]
    public DateTime? LastModifiedDate { get; set; }

    [Display(Name = "Created By")]
    public string? CreatedBy { get; set; }

    [Display(Name = "Modified By")]
    public string? ModifiedBy { get; set; }

    // Navigation property for Assets relationship
    public virtual ICollection<Asset> Assets { get; set; } = [];
}
