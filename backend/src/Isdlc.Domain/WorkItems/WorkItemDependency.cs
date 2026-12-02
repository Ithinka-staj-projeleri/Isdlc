using Isdlc.Domain.Common;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// Bekleme bağlantısı: <see cref="WorkItemId"/> waits for <see cref="WaitsForId"/>; both in the same project (karar 7a, 7b).
/// A link row: removed when the link is taken off; the audit log keeps both changes.
/// </summary>
public class WorkItemDependency : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int ProjectId { get; set; }

    public int WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public int WaitsForId { get; set; }
    public WorkItem WaitsFor { get; set; } = null!;
}
