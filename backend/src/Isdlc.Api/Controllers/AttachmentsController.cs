using Isdlc.Api.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>
/// A work item's attachments: /api/v1/projects/{projectId}/work-items/{workItemId}/attachments.
/// Contract: docs/work-items.md → 4.4, 6. Files reach the browser only through this controller.
/// </summary>
public class AttachmentsController(IAttachmentService attachmentService) : ApiControllerBase
{
    private const string Route = "/api/v1/projects/{projectId:int}/work-items/{workItemId:int}/attachments";

    /// <summary>
    /// Room for the multipart envelope around a file of the largest allowed size, so such a file still reaches
    /// AttachmentRules and gets its Turkish message; a larger request is cut off by the server.
    /// </summary>
    private const long MaxRequestBytes = AttachmentRules.MaxBytes + 1024 * 1024;

    /// <summary>One file in the form field "file": PDF, Excel or Word, at most 100 MB.</summary>
    [HttpPost(Route)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttachmentDto>> Upload(
        int projectId, int workItemId, IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream();
        var upload = file is null ? null : new AttachmentUpload(file.FileName, file.ContentType, file.Length, content!);

        var created = await attachmentService.UploadAsync(projectId, workItemId, upload, cancellationToken);
        return Created($"/api/v1/projects/{projectId}/work-items/{workItemId}/attachments/{created.Id}", created);
    }

    /// <summary>The file itself, with its original name as the download name.</summary>
    [HttpGet(Route + "/{attachmentId:int}")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken)
    {
        var attachment = await attachmentService.OpenAsync(projectId, workItemId, attachmentId, cancellationToken);
        // File() disposes the stream and writes Content-Disposition with filename* (UTF-8), so Turkish names survive.
        return File(attachment.Content, attachment.ContentType, attachment.FileName);
    }

    /// <summary>Takes the attachment off the work item; its record and file are kept (karar 13a).</summary>
    [HttpPost(Route + "/{attachmentId:int}/remove")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remove(
        int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken)
    {
        await attachmentService.RemoveAsync(projectId, workItemId, attachmentId, cancellationToken);
        return NoContent();
    }
}
