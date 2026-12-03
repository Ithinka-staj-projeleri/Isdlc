using Isdlc.Application.Common.Models;
using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// The project's work items and their waiting links. Contract: docs/work-items.md → 3, 4.2, 4.3, 7.
/// Common errors: 404 project or item missing, 409 project not writable (writes only).
/// A status change is checked for permission first (403), then for the items it waits for (400).
/// </summary>
public interface IWorkItemService
{
    /// <summary>In milestone order (items without one last), then in item order.</summary>
    Task<PagedResult<WorkItemListItemDto>> ListAsync(
        int projectId, WorkItemFilter filter, PageRequest pageRequest, CancellationToken cancellationToken);

    /// <summary>
    /// "Görevlerim": the signed-in user's items in every project of the company. Overdue first, then by due date (none
    /// last), then by project and code; with includeFinished, finished items come after the others.
    /// </summary>
    Task<PagedResult<MyWorkItemDto>> ListMineAsync(
        MyWorkItemFilter filter, PageRequest pageRequest, CancellationToken cancellationToken);

    Task<WorkItemDto> GetAsync(int projectId, int workItemId, CancellationToken cancellationToken);

    /// <summary>A new item in Backlog with the next code (GRV-001...), at the end of its group. 409 if two items got the same code at once.</summary>
    Task<WorkItemDto> CreateAsync(int projectId, SaveWorkItemDto request, CancellationToken cancellationToken);

    /// <summary>The form: every field, the status included. Refusals are thrown (403 / 400).</summary>
    Task<WorkItemDto> UpdateAsync(int projectId, int workItemId, SaveWorkItemDto request, CancellationToken cancellationToken);

    /// <summary>
    /// The same change on every selected item, each on its own (karar 7d): an item that breaks a rule is left unchanged
    /// and returned with the reason, the others are saved together.
    /// </summary>
    Task<BulkResultDto> BulkUpdateAsync(int projectId, BulkWorkItemsDto request, CancellationToken cancellationToken);

    /// <summary>One group's items in their new order; an item from another group moves into this one.</summary>
    Task ReorderAsync(int projectId, WorkItemOrderDto request, CancellationToken cancellationToken);

    /// <summary>The item waits for another one of the same project. Needs project management (karar 7b).</summary>
    Task AddWaitsForAsync(int projectId, int workItemId, AddWaitsForDto request, CancellationToken cancellationToken);

    Task RemoveWaitsForAsync(int projectId, int workItemId, int waitsForId, CancellationToken cancellationToken);
}
