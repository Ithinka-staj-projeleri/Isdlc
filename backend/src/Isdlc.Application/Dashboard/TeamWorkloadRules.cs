using System.Globalization;
using Isdlc.Application.Common.Models;
using Isdlc.Application.Dashboard.Dtos;
using Isdlc.Application.OpenIssues;
using Isdlc.Domain.OpenIssues;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Dashboard;

/// <summary>
/// Ekip iş yükü and the dates of the dashboard's "this week" list (Faz 5 · F2; Faz 8: work items instead of steps).
/// Pure rules with no database access. Contract: docs/dashboard-api.md → "Ekip iş yükü".
/// </summary>
public static class TeamWorkloadRules
{
    private static readonly StringComparer TurkishNames = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    /// <summary>Not done, canceled or duplicate: the item still asks for work.</summary>
    public static bool IsOpen(WorkItemStatus status) =>
        status is not (WorkItemStatus.Done or WorkItemStatus.Canceled or WorkItemStatus.Duplicate);

    /// <summary>An open item past its due date.</summary>
    public static bool IsOverdue(WorkItemStatus status, DateOnly? dueDate, DateOnly today) =>
        IsOpen(status) && dueDate is { } due && due < today;

    /// <summary>Every user with their load, the busiest first (open issues + open work items), then by name.</summary>
    public static IReadOnlyList<TeamMemberWorkloadDto> Compute(
        IReadOnlyCollection<WorkloadUserRow> users,
        IReadOnlyCollection<WorkloadOpenIssueRow> openIssues,
        IReadOnlyCollection<WorkloadWorkItemRow> workItems,
        DateOnly today) =>
        users
            .Select(user =>
            {
                var owned = openIssues.Where(i => i.OwnerUserId == user.Id && i.Status != OpenIssueStatus.Closed).ToList();
                var assigned = workItems.Where(w => w.AssigneeId == user.Id && IsOpen(w.Status)).ToList();
                return new TeamMemberWorkloadDto(
                    new UserSummaryDto(user.Id, user.FullName),
                    user.Permissions,
                    owned.Count,
                    owned.Count(i => OpenIssueRules.IsOverdue(i.Status, i.DueDate, today)),
                    assigned.Count,
                    assigned.Count(w => IsOverdue(w.Status, w.DueDate, today)));
            })
            .OrderByDescending(w => w.OpenIssues + w.OpenWorkItems)
            .ThenByDescending(w => w.OverdueOpenIssues + w.OverdueWorkItems)
            .ThenBy(w => w.User.FullName, TurkishNames)
            .ToList();

    /// <summary>The Sunday that ends the week of the day (weeks run Monday to Sunday); a Sunday is its own week's end.</summary>
    public static DateOnly EndOfWeek(DateOnly day) => day.AddDays((7 - (int)day.DayOfWeek) % 7);
}
