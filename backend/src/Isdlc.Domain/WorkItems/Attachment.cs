using Isdlc.Domain.Common;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// Görev eki: a PDF, Excel or Word file added to a work item (Faz 8, kararlar 9–13). The file itself is kept by
/// IFileStorage under <see cref="StorageKey"/>; only its name and details are here. Never deleted: a removed attachment
/// is marked (karar 13a) and its file stays. Contract: docs/work-items.md → Attachment, Dosya depolama.
/// </summary>
public class Attachment : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    public int WorkItemId { get; set; }

    public WorkItem WorkItem { get; set; } = null!;

    /// <summary>The name the user gave the file; shown and used as the download name, never as a path.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>The type of the extension (AttachmentRules.ContentTypes), not what the browser sent.</summary>
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    /// <summary>Where IFileStorage keeps the file (AttachmentRules.StorageKey). Never sent to the browser.</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <summary>Set when the attachment is removed; a removed attachment is not listed and cannot be downloaded.</summary>
    public DateTime? RemovedAt { get; set; }

    public int? RemovedById { get; set; }

    public User? RemovedBy { get; set; }
}
