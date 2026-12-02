using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Milestones and labels on a real database. Expectations: docs/work-items.md → 4.1, 4.5, 3.7.
/// Labels belong to the company, so every label here gets a name no other test uses.
/// </summary>
[Collection("Database")]
public class MilestoneAndLabelServiceTests(DatabaseFixture database)
{
    private async Task<T> MilestonesAsync<T>(string email, Func<IMilestoneService, Task<T>> action)
    {
        var userId = await TestProjects.UserIdAsync(database, email);
        await using var scope = database.CreateScope();
        return await action(new MilestoneService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(), new TestUser(userId)));
    }

    private Task MilestonesAsync(string email, Func<IMilestoneService, Task> action) =>
        MilestonesAsync(email, async s =>
        {
            await action(s);
            return true;
        });

    private async Task<T> LabelsAsync<T>(string email, bool isTenantAdmin, Func<ILabelService, Task<T>> action)
    {
        var userId = await TestProjects.UserIdAsync(database, email);
        await using var scope = database.CreateScope();
        return await action(new LabelService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(), new TestUser(userId, isTenantAdmin: isTenantAdmin)));
    }

    private static string UniqueName() => $"Etiket {Guid.NewGuid():N}"[..30];

    // --- Milestones ---

    [Fact]
    public async Task Create_WithoutProjectManagement_IsForbidden()
    {
        var projectId = await TestProjects.CreateAsync(database);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => MilestonesAsync(TestProjects.Developer,
            s => s.CreateAsync(projectId, new SaveMilestoneDto { Name = "Analiz" }, CancellationToken.None)));
        Assert.StartsWith("Aşama eklemek ve düzenlemek için", error.Message);
    }

    [Fact]
    public async Task CreateReorderAndDeactivate_ListsActiveOnesInOrderThenInactive()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var analysis = await MilestonesAsync(TestProjects.ProjectManager,
            s => s.CreateAsync(projectId, new SaveMilestoneDto { Name = "Analiz" }, CancellationToken.None));
        var design = await MilestonesAsync(TestProjects.ProjectManager,
            s => s.CreateAsync(projectId, new SaveMilestoneDto { Name = "Tasarım" }, CancellationToken.None));
        var test = await MilestonesAsync(TestProjects.ProjectManager,
            s => s.CreateAsync(projectId, new SaveMilestoneDto { Name = "Test" }, CancellationToken.None));
        Assert.Equal([1, 2, 3], new[] { analysis.SortOrder, design.SortOrder, test.SortOrder });

        await MilestonesAsync(TestProjects.ProjectManager, s => s.ReorderAsync(projectId,
            new MilestoneOrderDto { MilestoneIds = [test.Id, analysis.Id, design.Id] }, CancellationToken.None));
        await MilestonesAsync(TestProjects.ProjectManager, s => s.DeactivateAsync(projectId, test.Id, CancellationToken.None));

        var list = await MilestonesAsync(TestProjects.Developer, s => s.ListAsync(projectId, CancellationToken.None));
        Assert.Equal(["Analiz", "Tasarım", "Test"], list.Select(m => m.Name));
        Assert.False(list[2].IsActive);
    }

    [Fact]
    public async Task Reorder_MissingAnActiveMilestone_IsRefused()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var first = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        await TestWorkItems.CreateMilestoneAsync(database, projectId);

        await Assert.ThrowsAsync<BusinessRuleException>(() => MilestonesAsync(TestProjects.ProjectManager,
            s => s.ReorderAsync(projectId, new MilestoneOrderDto { MilestoneIds = [first] }, CancellationToken.None)));
    }

    [Fact]
    public async Task List_CountsItemsPerStatusCategory()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var milestoneId = await TestWorkItems.CreateMilestoneAsync(database, projectId);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.InProgress, milestoneId: milestoneId);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.InReview, milestoneId: milestoneId);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Duplicate, milestoneId: milestoneId);
        await TestWorkItems.CreateAsync(database, projectId, status: WorkItemStatus.Done);

        var milestone = Assert.Single(await MilestonesAsync(TestProjects.Developer,
            s => s.ListAsync(projectId, CancellationToken.None)));

        Assert.Equal(new MilestoneCountsDto(0, 0, 2, 0, 1), milestone.Counts);
    }

    // --- Labels ---

    [Fact]
    public async Task CreateLabel_NotAnAdministrator_IsForbidden()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => LabelsAsync(TestProjects.Developer, false,
            s => s.CreateAsync(new CreateLabelDto { Name = UniqueName(), Color = "#112233" }, CancellationToken.None)));
    }

    [Fact]
    public async Task CreateLabel_NameTaken_IsAConflict()
    {
        var name = UniqueName();
        await LabelsAsync(TestProjects.Manager, true,
            s => s.CreateAsync(new CreateLabelDto { Name = name, Color = "#112233" }, CancellationToken.None));

        var error = await Assert.ThrowsAsync<ConflictException>(() => LabelsAsync(TestProjects.Manager, true,
            s => s.CreateAsync(new CreateLabelDto { Name = $" {name} ", Color = "#445566" }, CancellationToken.None)));
        Assert.Equal("Bu adla bir etiket zaten var.", error.Message);
    }

    [Fact]
    public async Task UpdateLabel_Inactive_IsLeftOutOfTheActiveList()
    {
        var created = await LabelsAsync(TestProjects.Manager, true,
            s => s.CreateAsync(new CreateLabelDto { Name = UniqueName(), Color = "#aabbcc" }, CancellationToken.None));
        Assert.Equal("#AABBCC", created.Color);

        await LabelsAsync(TestProjects.Manager, true, s => s.UpdateAsync(created.Id,
            new UpdateLabelDto { Name = created.Name, Color = created.Color, IsActive = false }, CancellationToken.None));

        var active = await LabelsAsync(TestProjects.Developer, false, s => s.ListAsync(true, CancellationToken.None));
        var all = await LabelsAsync(TestProjects.Developer, false, s => s.ListAsync(false, CancellationToken.None));
        Assert.DoesNotContain(active, l => l.Id == created.Id);
        Assert.Contains(all, l => l.Id == created.Id && !l.IsActive);
    }
}
