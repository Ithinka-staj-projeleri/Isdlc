using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Dashboard.Dtos;
using Isdlc.Application.Identity;
using Isdlc.Application.Projects;
using Isdlc.Domain.OpenIssues;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.Dashboard;

/// <summary>
/// Reads one small row per active user, not-closed open issue and work item assignment, and lets TeamWorkloadRules
/// count them. Only open records count (they take records): a closed or postponed record waits for nobody.
/// </summary>
public class TeamWorkloadService(IApplicationDbContext dbContext, TimeProvider timeProvider) : ITeamWorkloadService
{
    private static readonly WorkItemStatus[] FinishedItems = [WorkItemStatus.Done, WorkItemStatus.Canceled, WorkItemStatus.Duplicate];

    public async Task<IReadOnlyList<TeamMemberWorkloadDto>> GetAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var open = ProjectStatusRules.OpenStatuses;

        var users = (await dbContext.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .Select(u => new { u.Id, u.FullName, u.IsTenantAdmin, Granted = u.Permissions.Select(p => p.Permission).ToList() })
            .ToListAsync(cancellationToken))
            .Select(u => new WorkloadUserRow(u.Id, u.FullName, PermissionRules.Effective(u.IsTenantAdmin, u.Granted)))
            .ToList();

        var openIssues = await dbContext.OpenIssues
            .AsNoTracking()
            .Where(x => x.OwnerUserId != null
                && x.Status != OpenIssueStatus.Closed
                && open.Contains(x.Project.Status))
            .Select(x => new WorkloadOpenIssueRow(x.OwnerUserId!.Value, x.Status, x.DueDate))
            .ToListAsync(cancellationToken);

        var workItems = await dbContext.WorkItemAssignees
            .AsNoTracking()
            .Where(a => !FinishedItems.Contains(a.WorkItem.Status) && open.Contains(a.WorkItem.Project.Status))
            .Select(a => new WorkloadWorkItemRow(a.UserId, a.WorkItem.Status, a.WorkItem.DueDate))
            .ToListAsync(cancellationToken);

        return TeamWorkloadRules.Compute(users, openIssues, workItems, today);
    }
}
