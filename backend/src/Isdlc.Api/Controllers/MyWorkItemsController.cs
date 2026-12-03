using Isdlc.Api.Common;
using Isdlc.Application.Common.Models;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>
/// "Görevlerim": the signed-in user's work items in every project, /api/v1/my-work-items. Contract: docs/work-items.md → 4.2a.
/// </summary>
public class MyWorkItemsController(IWorkItemService workItemService) : ApiControllerBase
{
    /// <summary>
    /// Filters: ?status=Todo&amp;status=InProgress&amp;overdue=true&amp;includeFinished=true&amp;q=depo.
    /// Paging: ?page=1&amp;pageSize=20
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<MyWorkItemDto>>(StatusCodes.Status200OK)]
    public async Task<PagedResult<MyWorkItemDto>> List(
        [FromQuery] MyWorkItemFilter filter, [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return await workItemService.ListMineAsync(filter, pageRequest, cancellationToken);
    }
}
