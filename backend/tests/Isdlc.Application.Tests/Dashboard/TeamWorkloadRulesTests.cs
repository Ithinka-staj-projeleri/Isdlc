using Isdlc.Application.Dashboard;
using Isdlc.Application.Dashboard.Dtos;
using Isdlc.Domain.Identity;
using Isdlc.Domain.OpenIssues;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Tests.Dashboard;

/// <summary>
/// Ekip iş yükü and the "this week" dates (Faz 5 · F2; Faz 8: work items instead of steps), no database.
/// Expectations: docs/dashboard-api.md → "Ekip iş yükü", docs/work-items.md → 9.
/// </summary>
public class TeamWorkloadRulesTests
{
    private static readonly DateOnly Today = new(2026, 11, 25); // a Wednesday

    // ---- Open and overdue work items ----

    [Theory]
    [InlineData(WorkItemStatus.Backlog, true)]
    [InlineData(WorkItemStatus.Todo, true)]
    [InlineData(WorkItemStatus.InProgress, true)]
    [InlineData(WorkItemStatus.InReview, true)]
    [InlineData(WorkItemStatus.Done, false)]
    [InlineData(WorkItemStatus.Canceled, false)]
    [InlineData(WorkItemStatus.Duplicate, false)]
    public void IsOpen_UntilFinished(WorkItemStatus status, bool expected) =>
        Assert.Equal(expected, TeamWorkloadRules.IsOpen(status));

    [Fact]
    public void IsOverdue_OpenAndPastItsDueDate()
    {
        Assert.True(TeamWorkloadRules.IsOverdue(WorkItemStatus.Todo, Today.AddDays(-1), Today));
        Assert.False(TeamWorkloadRules.IsOverdue(WorkItemStatus.Todo, Today, Today));
        Assert.False(TeamWorkloadRules.IsOverdue(WorkItemStatus.Todo, null, Today));
        Assert.False(TeamWorkloadRules.IsOverdue(WorkItemStatus.Done, Today.AddDays(-9), Today));
    }

    // ---- The load ----

    [Fact]
    public void Compute_CountsOpenIssuesAndWorkItems_BusiestFirst()
    {
        var users = new[]
        {
            new WorkloadUserRow(1, "Elif Yılmaz", [Permission.Analysis]),
            new WorkloadUserRow(5, "Can Öztürk", []),
            new WorkloadUserRow(6, "Zeynep Arslan", []),
        };
        var issues = new[]
        {
            new WorkloadOpenIssueRow(5, OpenIssueStatus.Open, Today.AddDays(-1)),       // overdue
            new WorkloadOpenIssueRow(5, OpenIssueStatus.InProgress, Today),
            new WorkloadOpenIssueRow(5, OpenIssueStatus.Closed, Today.AddDays(-9)),     // closed: not counted
            new WorkloadOpenIssueRow(1, OpenIssueStatus.Open, null),
        };
        var items = new[]
        {
            new WorkloadWorkItemRow(5, WorkItemStatus.InProgress, null),
            new WorkloadWorkItemRow(1, WorkItemStatus.Todo, Today.AddDays(-2)),           // overdue
            new WorkloadWorkItemRow(1, WorkItemStatus.Backlog, null),
            new WorkloadWorkItemRow(6, WorkItemStatus.Done, Today.AddDays(-2)),           // finished: not counted
        };

        var workload = TeamWorkloadRules.Compute(users, issues, items, Today);

        Assert.Equal(
            [
                (5, 2, 1, 1, 0), // Can: 2 open issues (1 overdue) + 1 item → 3, 1 overdue
                (1, 1, 0, 2, 1), // Elif: 1 issue + 2 items → 3, 1 overdue
                (6, 0, 0, 0, 0), // Zeynep: her only item is done
            ],
            workload.Select(w => (w.User.Id, w.OpenIssues, w.OverdueOpenIssues, w.OpenWorkItems, w.OverdueWorkItems)));
    }

    [Fact]
    public void Compute_EveryUserIsListed_EvenWithNothing()
    {
        var workload = TeamWorkloadRules.Compute(
            [new WorkloadUserRow(3, "Burak Şahin", [Permission.Approval])], [], [], Today);

        var member = Assert.Single(workload);
        Assert.Equal((0, 0, 0, 0), (member.OpenIssues, member.OverdueOpenIssues, member.OpenWorkItems, member.OverdueWorkItems));
        Assert.Equal([Permission.Approval], member.Permissions);
    }

    [Fact]
    public void Compute_SameLoad_ByNameInTurkishOrder()
    {
        var workload = TeamWorkloadRules.Compute(
            [
                new WorkloadUserRow(1, "Şule Kaya", []),
                new WorkloadUserRow(2, "Selin Koç", []),
                new WorkloadUserRow(3, "Ufuk Er", []),
            ],
            [], [], Today);

        Assert.Equal(["Selin Koç", "Şule Kaya", "Ufuk Er"], workload.Select(w => w.User.FullName));
    }

    // ---- This week ----

    [Theory]
    [InlineData("2026-11-23", "2026-11-29")] // Monday
    [InlineData("2026-11-25", "2026-11-29")] // Wednesday
    [InlineData("2026-11-29", "2026-11-29")] // Sunday: its own week's end
    public void EndOfWeek_IsTheSundayOfTheWeek(string day, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), TeamWorkloadRules.EndOfWeek(DateOnly.Parse(day)));
    }
}
