using Isdlc.Domain.Common;

namespace Isdlc.Domain.WorkItems;

/// <summary>A label given to a work item. A link row: removed when the label is taken off; the audit log keeps both changes.</summary>
public class WorkItemLabel : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    /// <summary>The work item's project, kept so the audit log lists the change under the project.</summary>
    public int ProjectId { get; set; }

    public int WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public int LabelId { get; set; }
    public Label Label { get; set; } = null!;
}
