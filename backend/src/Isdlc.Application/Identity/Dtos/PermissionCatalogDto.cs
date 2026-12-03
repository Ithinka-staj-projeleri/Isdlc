using Isdlc.Application.Common;
using Isdlc.Domain.Identity;

namespace Isdlc.Application.Identity.Dtos;

/// <summary>
/// GET /api/v1/permissions: the permission list, so the screen keeps no list of its own. There are no roles or ready-made
/// sets: the company administrator ticks the permissions one by one.
/// </summary>
public record PermissionCatalogDto(IReadOnlyList<PermissionDto> Permissions)
{
    public static PermissionCatalogDto Build() => new(
        Enum.GetValues<Permission>().Select(p => new PermissionDto(p, p.ToDisplayName())).ToList());
}

public record PermissionDto(Permission Value, string Name);
