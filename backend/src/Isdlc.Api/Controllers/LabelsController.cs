using Isdlc.Api.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>The company's labels: /api/v1/labels. Contract: docs/work-items.md → 4.5</summary>
public class LabelsController(ILabelService labelService) : ApiControllerBase
{
    /// <summary>?activeOnly=true for giving labels to work items.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LabelDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LabelDto>> List([FromQuery] bool activeOnly, CancellationToken cancellationToken)
    {
        return await labelService.ListAsync(activeOnly, cancellationToken);
    }

    [HttpPost]
    [ProducesResponseType<LabelDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LabelDto>> Create(CreateLabelDto request, CancellationToken cancellationToken)
    {
        var created = await labelService.CreateAsync(request, cancellationToken);
        return Created($"/api/v1/labels/{created.Id}", created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<LabelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<LabelDto> Update(int id, UpdateLabelDto request, CancellationToken cancellationToken)
    {
        return await labelService.UpdateAsync(id, request, cancellationToken);
    }
}
