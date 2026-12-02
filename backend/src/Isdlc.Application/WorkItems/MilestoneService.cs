using Isdlc.Application.Common;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Identity;
using Isdlc.Application.OpenIssues;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.Identity;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.WorkItems;

public class MilestoneService(IApplicationDbContext dbContext, ICurrentUserService currentUser) : IMilestoneService
{
    public async Task<IReadOnlyList<MilestoneDto>> ListAsync(int projectId, CancellationToken cancellationToken)
    {
        await dbContext.GetProjectAsync(projectId, cancellationToken);

        var milestones = await dbContext.Milestones
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .OrderBy(m => m.IsActive ? 0 : 1)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var statuses = await dbContext.WorkItems
            .AsNoTracking()
            .Where(w => w.ProjectId == projectId && w.MilestoneId != null)
            .GroupBy(w => new { w.MilestoneId, w.Status })
            .Select(g => new { g.Key.MilestoneId, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return milestones
            .Select(m => Map(m, statuses.Where(s => s.MilestoneId == m.Id).Select(s => (s.Status, s.Count))))
            .ToList();
    }

    public async Task<MilestoneDto> CreateAsync(int projectId, SaveMilestoneDto request, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);

        var milestone = new Milestone
        {
            ProjectId = projectId,
            SortOrder = await NextSortOrderAsync(projectId, cancellationToken),
        };
        Apply(milestone, request);
        dbContext.Milestones.Add(milestone);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Map(milestone, []);
    }

    public async Task<MilestoneDto> UpdateAsync(
        int projectId, int milestoneId, SaveMilestoneDto request, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);
        var milestone = await FindAsync(projectId, milestoneId, cancellationToken);

        Apply(milestone, request);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await ListAsync(projectId, cancellationToken)).Single(m => m.Id == milestoneId);
    }

    public async Task ReorderAsync(int projectId, MilestoneOrderDto request, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);

        var active = await dbContext.Milestones
            .Where(m => m.ProjectId == projectId && m.IsActive)
            .ToListAsync(cancellationToken);

        // [Required] on the DTO guarantees a list.
        var ids = request.MilestoneIds!;
        if (ids.Count != active.Count || ids.Distinct().Count() != ids.Count || ids.Any(id => active.All(m => m.Id != id)))
        {
            throw new BusinessRuleException("Projenin bütün aktif aşamaları birer kez gönderilmelidir.");
        }

        for (var i = 0; i < ids.Count; i++)
        {
            active.Single(m => m.Id == ids[i]).SortOrder = i + 1;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int projectId, int milestoneId, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);
        var milestone = await FindAsync(projectId, milestoneId, cancellationToken);

        milestone.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ActivateAsync(int projectId, int milestoneId, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);
        var milestone = await FindAsync(projectId, milestoneId, cancellationToken);

        if (!milestone.IsActive)
        {
            milestone.SortOrder = await NextSortOrderAsync(projectId, cancellationToken);
            milestone.IsActive = true;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    // ---- Helpers ----

    private async Task EnsureCanManageAsync(CancellationToken cancellationToken)
    {
        var user = await dbContext.LoadAccessAsync(currentUser.UserId, cancellationToken)
            ?? throw new ForbiddenException("İşlem yapmak için giriş yapılmalıdır.");

        if (!user.Has(Permission.ProjectManagement))
        {
            throw new ForbiddenException(PermissionMessages.ForMilestones(user.TenantAdmins));
        }
    }

    private async Task<Milestone> FindAsync(int projectId, int milestoneId, CancellationToken cancellationToken) =>
        await dbContext.Milestones.SingleOrDefaultAsync(m => m.ProjectId == projectId && m.Id == milestoneId, cancellationToken)
        ?? throw new NotFoundException("Aşama bulunamadı.");

    private async Task<int> NextSortOrderAsync(int projectId, CancellationToken cancellationToken) =>
        (await dbContext.Milestones
            .Where(m => m.ProjectId == projectId && m.IsActive)
            .MaxAsync(m => (int?)m.SortOrder, cancellationToken) ?? 0) + 1;

    private static void Apply(Milestone milestone, SaveMilestoneDto request)
    {
        // [Required] on the DTO guarantees a name.
        milestone.Name = request.Name!.Trim();
        milestone.Description = OpenIssueRules.Clean(request.Description);
        milestone.TargetDate = request.TargetDate;
    }

    private static MilestoneDto Map(Milestone m, IEnumerable<(WorkItemStatus Status, int Count)> statuses)
    {
        var counts = statuses
            .GroupBy(s => WorkItemRules.CategoryOf(s.Status))
            .ToDictionary(g => g.Key, g => g.Sum(s => s.Count));
        int CountOf(WorkItemStatusCategory category) => counts.GetValueOrDefault(category);

        return new MilestoneDto(
            m.Id, m.Name, m.Description, m.TargetDate, m.SortOrder, m.IsActive,
            new MilestoneCountsDto(
                CountOf(WorkItemStatusCategory.Waiting),
                CountOf(WorkItemStatusCategory.NotStarted),
                CountOf(WorkItemStatusCategory.Started),
                CountOf(WorkItemStatusCategory.Completed),
                CountOf(WorkItemStatusCategory.Canceled)));
    }
}
