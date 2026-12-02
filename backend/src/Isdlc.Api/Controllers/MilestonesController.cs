using Isdlc.Api.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>
/// The project's milestones: /api/v1/projects/{projectId}/milestones. Contract: docs/work-items.md → 4.1
/// It is a sub-resource of projects, so the routes are written in full ("/" ignores the base route).
/// </summary>
public class MilestonesController(IMilestoneService milestoneService) : ApiControllerBase
{
    private const string Route = "/api/v1/projects/{projectId:int}/milestones";

    [HttpGet(Route)]
    [ProducesResponseType<IReadOnlyList<MilestoneDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IReadOnlyList<MilestoneDto>> List(int projectId, CancellationToken cancellationToken)
    {
        return await milestoneService.ListAsync(projectId, cancellationToken);
    }

    [HttpPost(Route)]
    [ProducesResponseType<MilestoneDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MilestoneDto>> Create(
        int projectId, SaveMilestoneDto request, CancellationToken cancellationToken)
    {
        var created = await milestoneService.CreateAsync(projectId, request, cancellationToken);
        return Created($"/api/v1/projects/{projectId}/milestones/{created.Id}", created);
    }

    [HttpPut(Route + "/{milestoneId:int}")]
    [ProducesResponseType<MilestoneDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<MilestoneDto> Update(
        int projectId, int milestoneId, SaveMilestoneDto request, CancellationToken cancellationToken)
    {
        return await milestoneService.UpdateAsync(projectId, milestoneId, request, cancellationToken);
    }

    /// <summary>Every active milestone of the project, in the new order.</summary>
    [HttpPut(Route + "/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Order(int projectId, MilestoneOrderDto request, CancellationToken cancellationToken)
    {
        await milestoneService.ReorderAsync(projectId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost(Route + "/{milestoneId:int}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deactivate(int projectId, int milestoneId, CancellationToken cancellationToken)
    {
        await milestoneService.DeactivateAsync(projectId, milestoneId, cancellationToken);
        return NoContent();
    }

    [HttpPost(Route + "/{milestoneId:int}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Activate(int projectId, int milestoneId, CancellationToken cancellationToken)
    {
        await milestoneService.ActivateAsync(projectId, milestoneId, cancellationToken);
        return NoContent();
    }
}
