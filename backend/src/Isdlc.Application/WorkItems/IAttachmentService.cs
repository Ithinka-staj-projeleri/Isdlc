using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.WorkItems;

/// <summary>Work item attachments (Faz 8 · B3). Contract: docs/work-items.md → 4.4, 6.</summary>
public interface IAttachmentService
{
    /// <summary>Adds the file to the work item. 400 for a missing, empty, too large or unsupported file.</summary>
    Task<AttachmentDto> UploadAsync(
        int projectId, int workItemId, AttachmentUpload? upload, CancellationToken cancellationToken);

    /// <summary>The file of an attachment that is not removed; 404 otherwise.</summary>
    Task<AttachmentFile> OpenAsync(int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken);

    /// <summary>Takes the attachment off the work item; its record and file are kept (karar 13a).</summary>
    Task RemoveAsync(int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken);
}
