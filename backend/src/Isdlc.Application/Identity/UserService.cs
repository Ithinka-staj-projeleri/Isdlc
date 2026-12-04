using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Identity.Dtos;
using Isdlc.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.Identity;

public class UserService(IApplicationDbContext dbContext) : IUserService
{
    public async Task<IReadOnlyList<UserLookupDto>> ListActiveAsync(Permission? permission, CancellationToken cancellationToken)
    {
        var query = dbContext.Users.AsNoTracking().Where(u => u.IsActive);

        if (permission is { } wanted)
        {
            query = query.Where(u => u.IsTenantAdmin || u.Permissions.Any(p => p.Permission == wanted));
        }

        var users = await query
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.IsTenantAdmin, Granted = u.Permissions.Select(p => p.Permission).ToList() })
            .ToListAsync(cancellationToken);

        return users
            .Select(u => new UserLookupDto(u.Id, u.FullName, PermissionRules.Effective(u.IsTenantAdmin, u.Granted)))
            .ToList();
    }
}
