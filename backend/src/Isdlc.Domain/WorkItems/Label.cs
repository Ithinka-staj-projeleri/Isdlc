using Isdlc.Domain.Common;

namespace Isdlc.Domain.WorkItems;

/// <summary>
/// Etiket: defined by the company and given to work items (karar 5). Never deleted; made inactive instead: an inactive
/// label is not given to new items but stays on the old ones. Not a project record, so it is not audited.
/// </summary>
public class Label : AuditableEntity, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    /// <summary>Unique within the company.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>"#RRGGBB".</summary>
    public string Color { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
