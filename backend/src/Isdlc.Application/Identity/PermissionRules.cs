using Isdlc.Domain.Identity;

namespace Isdlc.Application.Identity;

/// <summary>
/// The permissions a user actually has. A company administrator has every permission whatever their boxes hold, so a new
/// company's first administrator can work at once; the stored boxes count again if the administrator mark is taken off.
/// Contract: docs/work-items.md → Kim ne yapabilir.
/// </summary>
public static class PermissionRules
{
    public static readonly IReadOnlyList<Permission> All = Enum.GetValues<Permission>();

    /// <summary>Every permission for an administrator, otherwise the granted ones in a fixed order.</summary>
    public static IReadOnlyList<Permission> Effective(bool isTenantAdmin, IEnumerable<Permission> granted) =>
        isTenantAdmin ? All : granted.Distinct().Order().ToList();
}
