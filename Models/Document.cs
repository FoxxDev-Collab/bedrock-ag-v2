namespace Compliance_Tracker.Models;

/// <summary>
/// Document - Structured document management with folders and permissions
/// Extends EvidenceFile concept with organizational features
/// </summary>
public class Document
{
    public int Id { get; set; }

    // File Reference (Documents are built on top of Evidence Files)
    public int EvidenceFileId { get; set; }
    public virtual EvidenceFile? EvidenceFile { get; set; }

    // Document Organization
    public int? FolderId { get; set; }
    public virtual DocumentFolder? Folder { get; set; }

    // Document Metadata
    public string DocumentTitle { get; set; } = string.Empty;
    public string? DocumentNumber { get; set; } // e.g., DOC-2025-001
    public string DocumentType { get; set; } = "General"; // Policy, Procedure, Plan, Report, Template, etc.
    public string? DocumentOwner { get; set; } // Person/team responsible for this document

    // Lifecycle Management
    public string Status { get; set; } = "Draft"; // Draft, Under Review, Approved, Published, Archived, Obsolete
    public DateTime? PublishDate { get; set; }
    public DateTime? ReviewDate { get; set; } // When document should be reviewed
    public DateTime? ExpirationDate { get; set; }
    public string? NextReviewer { get; set; }

    // Check-in/Check-out for editing control
    public bool IsCheckedOut { get; set; } = false;
    public string? CheckedOutBy { get; set; }
    public DateTime? CheckedOutDate { get; set; }
    public string? CheckOutNotes { get; set; }

    // Approval Workflow
    public bool RequiresApproval { get; set; } = false;
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public string? ApprovalNotes { get; set; }

    // Security and Access Control
    public string AccessLevel { get; set; } = "Internal"; // Public, Internal, Confidential, Restricted
    public bool InheritPermissions { get; set; } = true; // Inherit from parent folder

    // Relationships and References
    public string? RelatedDocuments { get; set; } // Comma-separated document IDs
    public string? Keywords { get; set; } // For search and categorization
    public string? Summary { get; set; } // Brief description for document library

    // Compliance Tracking
    public string? ComplianceFramework { get; set; } // NIST, CMMC, ISO, etc.
    public string? ControlReferences { get; set; } // Which controls this document satisfies
    public bool IsCritical { get; set; } = false; // Critical documents require special handling

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Navigation Properties
    public virtual ICollection<DocumentPermission> Permissions { get; set; } = new List<DocumentPermission>();
    public virtual ICollection<DocumentReview> Reviews { get; set; } = new List<DocumentReview>();
    public virtual ICollection<DocumentComment> Comments { get; set; } = new List<DocumentComment>();
}

/// <summary>
/// Document Folder - Hierarchical organization for documents
/// </summary>
public class DocumentFolder
{
    public int Id { get; set; }

    // Folder Identity
    public string FolderName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FolderPath { get; set; } = "/"; // Full path for breadcrumbs

    // Hierarchy
    public int? ParentFolderId { get; set; }
    public virtual DocumentFolder? ParentFolder { get; set; }
    public virtual ICollection<DocumentFolder> SubFolders { get; set; } = new List<DocumentFolder>();

    // Folder Settings
    public string? DefaultAccessLevel { get; set; } // Default access level for documents in this folder
    public string? Icon { get; set; } // Lucide icon name
    public int SortOrder { get; set; } = 0;

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;

    // Navigation Properties
    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
    public virtual ICollection<DocumentPermission> Permissions { get; set; } = new List<DocumentPermission>();
}

/// <summary>
/// Document Permission - Fine-grained access control for documents and folders
/// </summary>
public class DocumentPermission
{
    public int Id { get; set; }

    // Target (either Document or Folder)
    public int? DocumentId { get; set; }
    public virtual Document? Document { get; set; }
    public int? FolderId { get; set; }
    public virtual DocumentFolder? Folder { get; set; }

    // Permission Grant
    public string? UserId { get; set; } // Specific user
    public int? TeamId { get; set; } // Specific team
    public string? RoleName { get; set; } // All users with this role (Admin, User, etc.)

    // Permission Level
    public string PermissionType { get; set; } = "Read"; // Read, Write, Delete, Approve, Admin
    public bool AllowDownload { get; set; } = true;
    public bool AllowPrint { get; set; } = true;

    // Audit Trail
    public DateTime GrantedDate { get; set; } = DateTime.UtcNow;
    public string GrantedBy { get; set; } = string.Empty;
}

/// <summary>
/// Document Review - Track periodic reviews of documents
/// </summary>
public class DocumentReview
{
    public int Id { get; set; }

    // Document Reference
    public int DocumentId { get; set; }
    public virtual Document? Document { get; set; }

    // Review Information
    public DateTime ReviewDate { get; set; } = DateTime.UtcNow;
    public string ReviewedBy { get; set; } = string.Empty;
    public string ReviewStatus { get; set; } = "Pending"; // Pending, In Progress, Completed, Approved, Rejected
    public string? ReviewNotes { get; set; }

    // Review Outcome
    public string? Outcome { get; set; } // Approved, Needs Revision, Obsolete, etc.
    public DateTime? NextReviewDate { get; set; } // When next review should occur
    public string? RecommendedActions { get; set; }

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Document Comment - Collaboration and discussion on documents
/// </summary>
public class DocumentComment
{
    public int Id { get; set; }

    // Document Reference
    public int DocumentId { get; set; }
    public virtual Document? Document { get; set; }

    // Comment Content
    public string CommentText { get; set; } = string.Empty;
    public string CommentType { get; set; } = "General"; // General, Question, Suggestion, Issue, Approval

    // Threading (for replies)
    public int? ParentCommentId { get; set; }
    public virtual DocumentComment? ParentComment { get; set; }
    public virtual ICollection<DocumentComment> Replies { get; set; } = new List<DocumentComment>();

    // Status
    public bool IsResolved { get; set; } = false;
    public DateTime? ResolvedDate { get; set; }
    public string? ResolvedBy { get; set; }

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}
