using Isdlc.Api.Common;
using Isdlc.Application.Common.Models;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>
/// The project's work items: /api/v1/projects/{projectId}/work-items. Contract: docs/work-items.md → 4.2, 4.3
/// It is a sub-resource of projects, so the routes are written in full ("/" ignores the base route).
/// </summary>
public class WorkItemsController(IWorkItemService workItemService) : ApiControllerBase
{
    private const string Route = "/api/v1/projects/{projectId:int}/work-items";

    /// <summary>
    /// Filters: ?status=Todo&amp;status=InProgress&amp;milestoneId=4 (0 = without a milestone)&amp;labelId=3&amp;assigneeId=7&amp;q=GRV.
    /// Paging: ?page=1&amp;pageSize=100
    /// </summary>
    [HttpGet(Route)]
    [ProducesResponseType<PagedResult<WorkItemListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PagedResult<WorkItemListItemDto>> List(
        int projectId, [FromQuery] WorkItemFilter filter, [FromQuery] PageRequest pageRequest,
        CancellationToken cancellationToken)
    {
        return await workItemService.ListAsync(projectId, filter, pageRequest, cancellationToken);
    }

    [HttpGet(Route + "/{workItemId:int}")]
    [ProducesResponseType<WorkItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<WorkItemDto> Get(int projectId, int workItemId, CancellationToken cancellationToken)
    {
        return await workItemService.GetAsync(projectId, workItemId, cancellationToken);
    }

    [HttpPost(Route)]
    [ProducesResponseType<WorkItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkItemDto>> Create(
        int projectId, SaveWorkItemDto request, CancellationToken cancellationToken)
    {
        var created = await workItemService.CreateAsync(projectId, request, cancellationToken);
        return Created($"/api/v1/projects/{projectId}/work-items/{created.Id}", created);
    }

    /// <summary>The form: every field, the status included.</summary>
    [HttpPut(Route + "/{workItemId:int}")]
    [ProducesResponseType<WorkItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<WorkItemDto> Update(
        int projectId, int workItemId, SaveWorkItemDto request, CancellationToken cancellationToken)
    {
        return await workItemService.UpdateAsync(projectId, workItemId, request, cancellationToken);
    }

    /// <summary>The same change on several items; an item that breaks a rule is returned with the reason (karar 7d).</summary>
    [HttpPost(Route + "/bulk")]
    [ProducesResponseType<BulkResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<BulkResultDto> Bulk(int projectId, BulkWorkItemsDto request, CancellationToken cancellationToken)
    {
        return await workItemService.BulkUpdateAsync(projectId, request, cancellationToken);
    }

    [HttpPut(Route + "/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Order(int projectId, WorkItemOrderDto request, CancellationToken cancellationToken)
    {
        await workItemService.ReorderAsync(projectId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost(Route + "/{workItemId:int}/waits-for")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddWaitsFor(
        int projectId, int workItemId, AddWaitsForDto request, CancellationToken cancellationToken)
    {
        await workItemService.AddWaitsForAsync(projectId, workItemId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost(Route + "/{workItemId:int}/waits-for/{waitsForId:int}/remove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveWaitsFor(
        int projectId, int workItemId, int waitsForId, CancellationToken cancellationToken)
    {
        await workItemService.RemoveWaitsForAsync(projectId, workItemId, waitsForId, cancellationToken);
        return NoContent();
    }
}
