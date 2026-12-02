using Isdlc.Domain.Common;
using Isdlc.Domain.Identity;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// One of a work item's assignees. A link row: removed when the assignee is taken off; the audit log keeps both changes.
/// </summary>
public class WorkItemAssignee : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    /// <summary>The work item's project, kept so the audit log lists the change under the project.</summary>
    public int ProjectId { get; set; }

    public int WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
