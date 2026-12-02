using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Common.Models;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.Audit;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Work items on a real database. Every test creates its own project (TestProjects.CreateAsync(database)), so seed
/// projects are never changed. Expectations: docs/work-items.md → 3, 4.2, 4.3, 7.
/// Seed users: Elif (Analysis), Mert (Approval), Ayşe (Project management), Can (Development).
/// </summary>
[Collection("Database")]
public class WorkItemServiceTests(DatabaseFixture database)
{
    private static readonly PageRequest FirstPage = new() { Page = 1, PageSize = 100 };

    /// <summary>The service as one user would call it, with notifications kept for checking.</summary>
    private async Task<(T Result, RecordingNotificationService Notifications)> AsAsync<T>(
        string email, Func<IWorkItemService, Task<T>> action)
    {
        var userId = await TestProjects.UserIdAsync(database, email);
        await using var scope = database.CreateScope();
        var notifications = new RecordingNotificationService();
        var service = new WorkItemService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
            new TestUser(userId),
            notifications,
            TimeProvider.System);
        return (await action(service), notifications);
    }

    private async Task<RecordingNotificationService> AsAsync(string email, Func<IWorkItemService, Task> action) =>
        (await AsAsync(email, async service =>
        {
            await action(service);
            return true;
        })).Notifications;

    private static SaveWorkItemDto Form(WorkItemDto item, WorkItemStatus? status = null, bool? requiresApproval = null) => new()
    {
        Title = item.Title,
        Description = item.Description,
        MilestoneId = item.MilestoneId,
        Priority = item.Priority,
        DueDate = item.DueDate,
        AssigneeIds = item.Assignees.Select(a => a.Id).ToList(),
        LabelIds = item.Labels.Select(l => l.Id).ToList(),
        RequiresApproval = requiresApproval ?? item.RequiresApproval,
        Status = status,
    };

    private async Task<WorkItemDto> GetAsync(int projectId, int id) =>
        (await AsAsync(TestProjects.Analyst, s => s.GetAsync(projectId, id, CancellationToken.None))).Result;

    // --- Create ---

    [Fact]
    public async Task Create_TwoItems_GetIncreasingCodesInBacklogAtTheEndOfTheGroup()
    {
        var projectId = await TestProjects.CreateAsync(database);

        var (first, _) = await AsAsync(TestProjects.Developer, s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "Talep alınır" }, CancellationToken.None));
        var (second, _) = await AsAsync(TestProjects.Developer, s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "Kapsam onaylanır" }, CancellationToken.None));

        Assert.Equal(("GRV-001", 1), (first.Code, first.SortOrder));
        Assert.Equal(("GRV-002", 2), (second.Code, second.SortOrder));
        Assert.Equal(WorkItemStatus.Backlog, second.Status);
        Assert.Equal(WorkItemStatusCategory.Waiting, second.StatusCategory);
        Assert.Equal(WorkItemPriority.None, second.Priority);
    }

    [Fact]
    public async Task Create_WithAssignees_NotifiesThemButNotTheCreator()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var developerId = await TestProjects.UserIdAsync(database, TestProjects.Developer);
        var analystId = await TestProjects.UserIdAsync(database, TestProjects.Analyst);

        var (item, notifications) = await AsAsync(TestProjects.Analyst, s => s.CreateAsync(projectId, new SaveWorkItemDto
        {
            Title = "Kapsam onaylanır", AssigneeIds = [developerId, analystId, developerId],
        }, CancellationToken.None));

        Assert.Equal(2, item.Assignees.Count);
        var sent = Assert.Single(notifications.Sent);
        Assert.Equal([developerId], sent.UserIds);
        Assert.Equal($"{item.Code} Kapsam onaylanır görevine sorumlu olarak eklendiniz.", sent.Message);
    }

    [Fact]
    public async Task Create_MarkedForApprovalWithoutApproval_IsForbidden()
    {
        var projectId = await TestProjects.CreateAsync(database);

        await Assert.ThrowsAsync<ForbiddenException>(() => AsAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "Onaylı", RequiresApproval = true }, CancellationToken.None)));

        var (item, _) = await AsAsync(TestProjects.Manager,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "Onaylı", RequiresApproval = true }, CancellationToken.None));
        Assert.True(item.RequiresApproval);
    }

    [Fact]
    public async Task Create_InInactiveMilestone_IsAFieldError()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId, isActive: false);

        var error = await Assert.ThrowsAsync<FieldValidationException>(() => AsAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "X", MilestoneId = milestoneId }, CancellationToken.None)));

        Assert.Equal(["Pasif aşamaya görev eklenemez."], error.Errors["milestoneId"]);
    }

    [Fact]
    public async Task Create_WithInactiveLabel_IsAFieldError()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var labelId = await TestWorkItems.CreateLabelAsync(database, isActive: false);

        var error = await Assert.ThrowsAsync<FieldValidationException>(() => AsAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "X", LabelIds = [labelId] }, CancellationToken.None)));

        Assert.Equal(["Pasif etiket göreve verilemez."], error.Errors["labelIds"]);
    }

    [Fact]
    public async Task Create_OnClosedProject_IsAConflict()
    {
        var projectId = await TestProjects.CreateAsync(database, null, ProjectStatus.Closed);

        await Assert.ThrowsAsync<ConflictException>(() => AsAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "X" }, CancellationToken.None)));
    }

    // --- Form: status rules (3.1, 3.2) ---

    [Fact]
    public async Task Update_StartWhileAwaitedItemIsOpen_IsRefusedWithItsName()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var awaitedId = await TestWorkItems.CreateAsync(database, projectId, "Kapsam onaylanır", WorkItemStatus.Todo);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, "Teklif hazırlanır");
        await TestWorkItems.LinkAsync(database, itemId, awaitedId);
        var item = await GetAsync(projectId, itemId);

        Assert.True(item.IsBlocked);
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.InProgress), CancellationToken.None)));
        Assert.Equal("Bu görev başlamadan önce şu görevler bitmeli: GRV-001 Kapsam onaylanır", error.Message);

        // Moving between Backlog and Todo is free.
        var (moved, _) = await AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.Todo), CancellationToken.None));
        Assert.Equal(WorkItemStatus.Todo, moved.Status);
    }

    [Fact]
    public async Task Update_ApprovalItemToDoneWithoutApproval_IsForbiddenBeforeTheWaitingCheck()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var awaitedId = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Todo);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, requiresApproval: true);
        await TestWorkItems.LinkAsync(database, itemId, awaitedId);
        var item = await GetAsync(projectId, itemId);

        await Assert.ThrowsAsync<ForbiddenException>(() => AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.Done), CancellationToken.None)));

        // The approver is then stopped by the waiting rule.
        await Assert.ThrowsAsync<BusinessRuleException>(() => AsAsync(TestProjects.Manager,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.Done), CancellationToken.None)));
    }

    [Fact]
    public async Task Update_ClearingTheApprovalFlagWithoutApproval_IsForbidden()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, requiresApproval: true);
        var item = await GetAsync(projectId, itemId);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, requiresApproval: false), CancellationToken.None)));
        Assert.StartsWith("«Onay gerekir» işaretini değiştirmek için", error.Message);
    }

    [Fact]
    public async Task Update_DoneThenReopened_SetsAndClearsCompletedAt()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.InProgress);
        var item = await GetAsync(projectId, itemId);

        var (done, _) = await AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.Done), CancellationToken.None));
        Assert.NotNull(done.CompletedAt);
        Assert.Equal(WorkItemStatusCategory.Completed, done.StatusCategory);

        var (reopened, _) = await AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(done, WorkItemStatus.Todo), CancellationToken.None));
        Assert.Null(reopened.CompletedAt);
    }

    [Fact]
    public async Task Update_ReplacesAssigneesAndLabels_AndTheAuditLogKeepsTheRemoval()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var developerId = await TestProjects.UserIdAsync(database, TestProjects.Developer);
        var analystId = await TestProjects.UserIdAsync(database, TestProjects.Analyst);
        var labelId = await TestWorkItems.CreateLabelAsync(database);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, assigneeIds: [developerId]);
        var item = await GetAsync(projectId, itemId);

        var (updated, notifications) = await AsAsync(TestProjects.ProjectManager, s => s.UpdateAsync(projectId, itemId,
            Form(item) with { AssigneeIds = [analystId], LabelIds = [labelId] }, CancellationToken.None));

        Assert.Equal([analystId], updated.Assignees.Select(a => a.Id));
        Assert.Equal([labelId], updated.Labels.Select(l => l.Id));
        Assert.Equal([analystId], Assert.Single(notifications.Sent).UserIds);

        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var removal = await db.AuditLogs.AsNoTracking().SingleAsync(l =>
            l.ProjectId == projectId && l.EntityName == nameof(WorkItemAssignee) && l.Action == AuditAction.Deleted);
        Assert.Contains(developerId.ToString(), removal.Changes);
    }

    [Fact]
    public async Task Update_InactiveLabelAlreadyOnTheItem_MayStay()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var labelId = await TestWorkItems.CreateLabelAsync(database);
        var (item, _) = await AsAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveWorkItemDto { Title = "X", LabelIds = [labelId] }, CancellationToken.None));

        await using (var scope = database.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            (await db.Labels.SingleAsync(l => l.Id == labelId)).IsActive = false;
            await db.SaveChangesAsync();
        }

        var (updated, _) = await AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, item.Id, Form(item) with { Title = "Y" }, CancellationToken.None));
        Assert.Equal([labelId], updated.Labels.Select(l => l.Id));
    }

    // --- Notifications (7) ---

    [Fact]
    public async Task Update_LastAwaitedItemFinishes_TellsTheWaitingItemsAssignees()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var developerId = await TestProjects.UserIdAsync(database, TestProjects.Developer);
        var firstId = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Done);
        var secondId = await TestWorkItems.CreateAsync(database, projectId, "Kapsam onaylanır", WorkItemStatus.InReview);
        var waitingId = await TestWorkItems.CreateAsync(database, projectId, "Teklif hazırlanır", assigneeIds: [developerId]);
        await TestWorkItems.LinkAsync(database, waitingId, firstId);
        await TestWorkItems.LinkAsync(database, waitingId, secondId);
        var second = await GetAsync(projectId, secondId);

        var (_, notifications) = await AsAsync(TestProjects.Analyst,
            s => s.UpdateAsync(projectId, secondId, Form(second, WorkItemStatus.Done), CancellationToken.None));

        var sent = Assert.Single(notifications.Sent);
        Assert.Equal([developerId], sent.UserIds);
        Assert.Equal("GRV-003 Teklif hazırlanır görevi artık başlayabilir.", sent.Message);
    }

    [Fact]
    public async Task Update_ApprovalItemToReview_TellsTheApprovers()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var itemId = await TestWorkItems.CreateAsync(database, projectId, "Kapsam onaylanır", WorkItemStatus.InProgress, requiresApproval: true);
        var item = await GetAsync(projectId, itemId);

        var (_, notifications) = await AsAsync(TestProjects.Developer,
            s => s.UpdateAsync(projectId, itemId, Form(item, WorkItemStatus.InReview), CancellationToken.None));

        var sent = Assert.Single(notifications.Sent);
        Assert.Equal(Permission.Approval, sent.Permission);
        Assert.Equal("GRV-001 Kapsam onaylanır görevi onayınızı bekliyor.", sent.Message);
    }

    // --- Bulk (3.6) ---

    [Fact]
    public async Task Bulk_SavesTheItemsThatPass_AndReturnsTheOthersWithTheReason()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var openId = await TestWorkItems.CreateAsync(database, projectId, "Kapsam onaylanır", WorkItemStatus.Todo);
        var freeId = await TestWorkItems.CreateAsync(database, projectId);
        var blockedId = await TestWorkItems.CreateAsync(database, projectId);
        var approvalId = await TestWorkItems.CreateAsync(database, projectId, requiresApproval: true);
        await TestWorkItems.LinkAsync(database, blockedId, openId);

        var (result, _) = await AsAsync(TestProjects.Developer, s => s.BulkUpdateAsync(projectId, new BulkWorkItemsDto
        {
            WorkItemIds = [freeId, blockedId, approvalId], Status = WorkItemStatus.Done, Priority = WorkItemPriority.High,
        }, CancellationToken.None));

        Assert.Equal(["GRV-002"], result.Updated);
        Assert.Equal(
            ["GRV-003: Bu görev başlamadan önce şu görevler bitmeli: GRV-001 Kapsam onaylanır", "GRV-004"],
            result.Skipped.Select(s => s.Code == "GRV-003" ? $"{s.Code}: {s.Reason}" : s.Code));

        // A skipped item is left unchanged, the priority included.
        var blocked = await TestWorkItems.GetAsync(database, blockedId);
        Assert.Equal((WorkItemStatus.Backlog, WorkItemPriority.None), (blocked.Status, blocked.Priority));
        var free = await TestWorkItems.GetAsync(database, freeId);
        Assert.Equal((WorkItemStatus.Done, WorkItemPriority.High), (free.Status, free.Priority));
    }

    [Fact]
    public async Task Bulk_AwaitedItemInTheSameRequest_LetsTheWaitingOnePass()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var firstId = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.InReview);
        var secondId = await TestWorkItems.CreateAsync(database, projectId);
        await TestWorkItems.LinkAsync(database, firstId, secondId);

        // GRV-001 waits for GRV-002, which is listed later: GRV-001 is tried again after GRV-002 is done.
        var (result, _) = await AsAsync(TestProjects.Developer, s => s.BulkUpdateAsync(projectId, new BulkWorkItemsDto
        {
            WorkItemIds = [firstId, secondId], Status = WorkItemStatus.Done,
        }, CancellationToken.None));

        Assert.Equal(["GRV-001", "GRV-002"], result.Updated);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public async Task Bulk_AddsAndRemovesAssigneesAndMovesToAMilestone()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var developerId = await TestProjects.UserIdAsync(database, TestProjects.Developer);
        var analystId = await TestProjects.UserIdAsync(database, TestProjects.Analyst);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        var firstId = await TestWorkItems.CreateAsync(database, projectId, assigneeIds: [developerId]);
        var secondId = await TestWorkItems.CreateAsync(database, projectId);

        await AsAsync(TestProjects.ProjectManager, s => s.BulkUpdateAsync(projectId, new BulkWorkItemsDto
        {
            WorkItemIds = [firstId, secondId], MilestoneId = milestoneId,
            AddAssigneeIds = [analystId], RemoveAssigneeIds = [developerId],
        }, CancellationToken.None));

        foreach (var id in new[] { firstId, secondId })
        {
            var item = await TestWorkItems.GetAsync(database, id);
            Assert.Equal(milestoneId, item.MilestoneId);
            Assert.Equal([analystId], item.Assignees.Select(a => a.UserId));
        }
    }

    [Fact]
    public async Task Bulk_ItemOfAnotherProject_IsNotFound()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var otherProjectId = await TestProjects.CreateAsync(database);
        var otherId = await TestWorkItems.CreateAsync(database, otherProjectId);

        await Assert.ThrowsAsync<NotFoundException>(() => AsAsync(TestProjects.Developer, s => s.BulkUpdateAsync(
            projectId, new BulkWorkItemsDto { WorkItemIds = [otherId], Status = WorkItemStatus.Todo }, CancellationToken.None)));
    }

    // --- Order ---

    [Fact]
    public async Task Reorder_MovesAnItemIntoTheGroupAndNumbersTheGroupAgain()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        var aId = await TestWorkItems.CreateAsync(database, projectId, milestoneId: milestoneId);
        var bId = await TestWorkItems.CreateAsync(database, projectId, milestoneId: milestoneId);
        var looseId = await TestWorkItems.CreateAsync(database, projectId);

        await AsAsync(TestProjects.Developer, s => s.ReorderAsync(projectId,
            new WorkItemOrderDto { MilestoneId = milestoneId, WorkItemIds = [looseId, bId] }, CancellationToken.None));

        var (list, _) = await AsAsync(TestProjects.Developer,
            s => s.ListAsync(projectId, new WorkItemFilter { MilestoneId = milestoneId }, FirstPage, CancellationToken.None));
        Assert.Equal([looseId, bId, aId], list.Items.Select(i => i.Id));
        Assert.Equal([1, 2, 3], list.Items.Select(i => i.SortOrder));
    }

    // --- Links (3.3) ---

    [Fact]
    public async Task AddWaitsFor_WithoutProjectManagement_IsForbidden()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var aId = await TestWorkItems.CreateAsync(database, projectId);
        var bId = await TestWorkItems.CreateAsync(database, projectId);

        await Assert.ThrowsAsync<ForbiddenException>(() => AsAsync(TestProjects.Developer,
            s => s.AddWaitsForAsync(projectId, bId, new AddWaitsForDto { WaitsForId = aId }, CancellationToken.None)));
    }

    [Fact]
    public async Task AddWaitsFor_LoopOrOtherProject_IsRefused_AndALinkCanBeRemoved()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var otherProjectId = await TestProjects.CreateAsync(database);
        var aId = await TestWorkItems.CreateAsync(database, projectId);
        var bId = await TestWorkItems.CreateAsync(database, projectId);
        var otherId = await TestWorkItems.CreateAsync(database, otherProjectId);

        await AsAsync(TestProjects.ProjectManager,
            s => s.AddWaitsForAsync(projectId, bId, new AddWaitsForDto { WaitsForId = aId }, CancellationToken.None));

        var loop = await Assert.ThrowsAsync<BusinessRuleException>(() => AsAsync(TestProjects.ProjectManager,
            s => s.AddWaitsForAsync(projectId, aId, new AddWaitsForDto { WaitsForId = bId }, CancellationToken.None)));
        Assert.Equal("Bu bağlantı döngü oluşturur: GRV-002 zaten bu görevi bekliyor.", loop.Message);

        var other = await Assert.ThrowsAsync<BusinessRuleException>(() => AsAsync(TestProjects.ProjectManager,
            s => s.AddWaitsForAsync(projectId, aId, new AddWaitsForDto { WaitsForId = otherId }, CancellationToken.None)));
        Assert.Equal("Görev yalnızca aynı projedeki görevleri bekleyebilir.", other.Message);

        var b = await GetAsync(projectId, bId);
        Assert.Equal(["GRV-001"], b.WaitsFor.Select(w => w.Code));
        Assert.Equal(["GRV-002"], (await GetAsync(projectId, aId)).WaitedBy.Select(w => w.Code));

        await AsAsync(TestProjects.ProjectManager, s => s.RemoveWaitsForAsync(projectId, bId, aId, CancellationToken.None));
        Assert.Empty((await GetAsync(projectId, bId)).WaitsFor);
    }

    // --- List ---

    [Fact]
    public async Task List_FiltersByStatusesAndItemsWithoutMilestone()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Todo, milestoneId: milestoneId);
        var looseTodo = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Todo);
        var looseDone = await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Done);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Backlog);

        var (list, _) = await AsAsync(TestProjects.Developer, s => s.ListAsync(projectId, new WorkItemFilter
        {
            MilestoneId = 0, Status = [WorkItemStatus.Todo, WorkItemStatus.Done],
        }, FirstPage, CancellationToken.None));

        Assert.Equal([looseTodo, looseDone], list.Items.Select(i => i.Id));
        Assert.Equal(2, list.TotalCount);
    }

    [Fact]
    public async Task List_ItemsWithoutMilestone_ComeAfterTheMilestones()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var looseId = await TestWorkItems.CreateAsync(database, projectId);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        var inMilestoneId = await TestWorkItems.CreateAsync(database, projectId, milestoneId: milestoneId);

        var (list, _) = await AsAsync(TestProjects.Developer,
            s => s.ListAsync(projectId, new WorkItemFilter(), FirstPage, CancellationToken.None));

        Assert.Equal([inMilestoneId, looseId], list.Items.Select(i => i.Id));
    }
}
