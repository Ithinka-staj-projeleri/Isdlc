using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// The sample projects' milestones and work items (Seed/sample-projects.json, Faz 8 · B7), loaded by the fixture as in
/// development. The samples must show only what the screens allow, so the rules are checked on the loaded data.
/// </summary>
[Collection("Database")]
public class SampleWorkItemsTests(DatabaseFixture database)
{
    [Fact]
    public async Task SampleProject14_HasItsMilestonesInOrderAndNumberedItems()
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var projectId = await db.Projects.Where(p => p.Code == "14").Select(p => p.Id).SingleAsync();

        var milestones = await db.Milestones.Where(m => m.ProjectId == projectId).OrderBy(m => m.SortOrder)
            .Select(m => m.Name).ToListAsync();
        var codes = await db.WorkItems.Where(w => w.ProjectId == projectId).OrderBy(w => w.Code)
            .Select(w => w.Code).ToListAsync();

        Assert.Equal(["Analiz", "Tasarım", "Geliştirme", "Test ve Kabul", "Canlıya Geçiş"], milestones);
        Assert.Equal("GRV-001", codes[0]);
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public async Task SampleWorkItems_StartedOnesWaitOnlyForFinishedOnes_AndHaveTheirTimestamps()
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        // Only the samples: other tests add their own projects to the same database.
        string[] sampleCodes = ["14", "15", "16", "17", "18", "9", "19", "14 / EG-01"];
        var sampleProjectIds = await db.Projects.Where(p => sampleCodes.Contains(p.Code)).Select(p => p.Id).ToListAsync();

        var links = await db.WorkItemDependencies.AsNoTracking()
            .Where(d => sampleProjectIds.Contains(d.ProjectId))
            .Select(d => new { Waiting = d.WorkItem.Status, Awaited = d.WaitsFor.Status })
            .ToListAsync();
        var items = await db.WorkItems.AsNoTracking()
            .Where(w => sampleProjectIds.Contains(w.ProjectId))
            .Select(w => new { w.Status, w.CompletedAt, w.CanceledAt })
            .ToListAsync();

        Assert.NotEmpty(links);
        Assert.All(links, l => Assert.True(
            !WorkItemRules.NeedsAwaitedItemsFinished(l.Waiting) || WorkItemRules.IsFinished(l.Awaited)));
        Assert.All(items, w =>
        {
            Assert.Equal(w.Status == WorkItemStatus.Done, w.CompletedAt is not null);
            Assert.Equal(WorkItemRules.CategoryOf(w.Status) == WorkItemStatusCategory.Canceled, w.CanceledAt is not null);
        });
    }

    [Fact]
    public async Task SampleLabels_AreTheCompanysAndActive()
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var names = await db.Labels.Where(l => l.IsActive).Select(l => l.Name).ToListAsync();

        Assert.Subset(names.ToHashSet(), new HashSet<string> { "Analiz", "Tasarım", "Geliştirme", "Test", "Müşteri" });
    }
}
