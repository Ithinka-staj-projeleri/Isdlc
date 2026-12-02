using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// The project's milestones. Everyone reads them; adding, editing, ordering and deactivating need project management.
/// Contract: docs/work-items.md → 4.1. Errors: 403 permission, 404 project or milestone missing, 409 project not writable.
/// </summary>
public interface IMilestoneService
{
    /// <summary>Active ones in their order, then the inactive ones; each with its items counted per status category.</summary>
    Task<IReadOnlyList<MilestoneDto>> ListAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>Added after the last active milestone.</summary>
    Task<MilestoneDto> CreateAsync(int projectId, SaveMilestoneDto request, CancellationToken cancellationToken);

    Task<MilestoneDto> UpdateAsync(int projectId, int milestoneId, SaveMilestoneDto request, CancellationToken cancellationToken);

    /// <summary>milestoneIds: every active milestone of the project, each once, in the new order.</summary>
    Task ReorderAsync(int projectId, MilestoneOrderDto request, CancellationToken cancellationToken);

    /// <summary>Its items stay in it; it takes no new ones.</summary>
    Task DeactivateAsync(int projectId, int milestoneId, CancellationToken cancellationToken);

    /// <summary>Active again, after the last active milestone.</summary>
    Task ActivateAsync(int projectId, int milestoneId, CancellationToken cancellationToken);
}
