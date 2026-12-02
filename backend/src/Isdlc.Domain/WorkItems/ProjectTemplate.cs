using Isdlc.Domain.Common;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// A company's list of milestones and work items a new project can start from (karar 15b). It is always read and written
/// whole, so the milestones, items and links are one JSON column (docs/work-items.md → ProjectTemplate).
/// Not a project record: it is not in a project's history.
/// </summary>
public class ProjectTemplate : AuditableEntity, ITenantOwned
{
    public const int MaxContentLength = 200_000;

    public int Id { get; set; }

    public int TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>{"milestones": [...], "workItems": [...], "links": [...]}; see ProjectTemplateContentDto.</summary>
    public string Content { get; set; } = "{}";

    /// <summary>Never deleted; an inactive template cannot be chosen for a new project.</summary>
    public bool IsActive { get; set; } = true;
}
