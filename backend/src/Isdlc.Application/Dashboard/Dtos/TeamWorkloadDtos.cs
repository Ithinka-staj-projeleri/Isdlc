using Isdlc.Application.Common.Models;
using Isdlc.Domain.Identity;
using Isdlc.Domain.OpenIssues;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Dashboard.Dtos;

/// <summary>
/// One team member's load (Faz 5 · F2; Faz 8): open issues they own and work items they are assigned to, on open
/// records. Shared with the person profile and the owner suggestion (F9). Contract: docs/dashboard-api.md → "Ekip iş yükü".
/// </summary>
public record TeamMemberWorkloadDto(
    UserSummaryDto User,
    IReadOnlyList<Permission> Permissions, // the user's permissions, in the list's order
    int OpenIssues,         // not closed, owned by the user
    int OverdueOpenIssues,  // of those, past the due date
    int OpenWorkItems,      // not finished, the user is one of the assignees
    int OverdueWorkItems);  // of those, past the due date

// ---- What the rules count (one row per record) ----

public record WorkloadUserRow(int Id, string FullName, IReadOnlyList<Permission> Permissions);

public record WorkloadOpenIssueRow(int OwnerUserId, OpenIssueStatus Status, DateOnly? DueDate);

/// <summary>One assignment of a work item on an open record: an item with two assignees is two rows.</summary>
public record WorkloadWorkItemRow(int AssigneeId, WorkItemStatus Status, DateOnly? DueDate);
