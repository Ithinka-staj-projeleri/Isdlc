using Isdlc.Application.Common.Interfaces;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.Common;

/// <summary>
/// Work items, milestones, labels and waiting links written straight to the database, so a test sets up its starting
/// point in one line and checks only the service call it is about (docs/work-items.md → 12).
/// </summary>
public static class TestWorkItems
{
    /// <summary>A work item with the next code of the project (GRV-001...), at the end of its group.</summary>
    public static async Task<int> CreateAsync(
        DatabaseFixture database, int projectId, string title = "Test görevi",
        WorkItemStatus status = WorkItemStatus.Backlog, int? milestoneId = null, bool requiresApproval = false,
        IReadOnlyCollection<int>? assigneeIds = null, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var count = await db.WorkItems.CountAsync(x => x.ProjectId == projectId);
        var item = new WorkItem
        {
            ProjectId = projectId,
            Code = $"GRV-{count + 1:D3}",
            Title = title,
            Status = status,
            MilestoneId = milestoneId,
            RequiresApproval = requiresApproval,
            SortOrder = await db.WorkItems.CountAsync(x => x.ProjectId == projectId && x.MilestoneId == milestoneId) + 1,
        };
        foreach (var userId in assigneeIds ?? [])
        {
            item.Assignees.Add(new WorkItemAssignee { ProjectId = projectId, UserId = userId });
        }

        db.WorkItems.Add(item);
        await db.SaveChangesAsync();
        return item.Id;
    }

    /// <summary><paramref name="workItemId"/> waits for <paramref name="waitsForId"/>.</summary>
    public static async Task LinkAsync(DatabaseFixture database, int workItemId, int waitsForId, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var projectId = await db.WorkItems.Where(x => x.Id == workItemId).Select(x => x.ProjectId).SingleAsync();
        db.WorkItemDependencies.Add(new WorkItemDependency
        {
            ProjectId = projectId, WorkItemId = workItemId, WaitsForId = waitsForId,
        });
        await db.SaveChangesAsync();
    }

    public static async Task<int> CreateMilestoneAsync(
        DatabaseFixture database, int projectId, string name = "Test aşaması", bool isActive = true, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var milestone = new Milestone
        {
            ProjectId = projectId,
            Name = name,
            IsActive = isActive,
            SortOrder = await db.Milestones.CountAsync(m => m.ProjectId == projectId) + 1,
        };
        db.Milestones.Add(milestone);
        await db.SaveChangesAsync();
        return milestone.Id;
    }

    /// <summary>A label with a name no other test uses (names are unique within a company).</summary>
    public static async Task<int> CreateLabelAsync(DatabaseFixture database, bool isActive = true, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var label = new Label { Name = $"E-{Guid.NewGuid():N}"[..20], Color = "#3366FF", IsActive = isActive };
        db.Labels.Add(label);
        await db.SaveChangesAsync();
        return label.Id;
    }

    public static async Task<WorkItem> GetAsync(DatabaseFixture database, int workItemId, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.WorkItems.AsNoTracking()
            .Include(x => x.Assignees)
            .Include(x => x.Labels)
            .SingleAsync(x => x.Id == workItemId);
    }

    private static AsyncServiceScope Scope(DatabaseFixture database, int? tenantId) =>
        tenantId is { } id ? database.CreateScope(id) : database.CreateScope();
}
