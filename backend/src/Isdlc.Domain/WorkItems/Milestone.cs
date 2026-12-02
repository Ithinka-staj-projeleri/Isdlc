using Isdlc.Domain.Common;
using Isdlc.Domain.Projects;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// Aşama: a milestone that groups the project's work items (Faz 8). Never deleted; made inactive instead (karar 8).
/// Its progress is not stored; it is counted from its work items. Contract: docs/work-items.md → Milestone.
/// </summary>
public class Milestone : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public DateOnly? TargetDate { get; set; }

    /// <summary>Order within the project, from 1.</summary>
    public int SortOrder { get; set; }

    /// <summary>An inactive milestone is listed last and takes no new work items.</summary>
    public bool IsActive { get; set; } = true;
}
