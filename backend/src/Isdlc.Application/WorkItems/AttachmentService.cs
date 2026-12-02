using Isdlc.Application.Common;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Common.Models;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// Work item attachments (Faz 8 · B3). Anyone in the company may add, download and remove them (karar 22); adding and
/// removing need a project that takes records. Rules: AttachmentRules; contract: docs/work-items.md → 4.4, 6.
/// </summary>
public class AttachmentService(
    IApplicationDbContext dbContext,
    IFileStorage fileStorage,
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : IAttachmentService
{
    public const string FileField = "file";

    public const string NoFileMessage = "Dosya seçilmelidir.";

    private const string WorkItemNotFound = "Görev bulunamadı.";

    private const string AttachmentNotFound = "Ek bulunamadı.";

    public async Task<AttachmentDto> UploadAsync(
        int projectId, int workItemId, AttachmentUpload? upload, CancellationToken cancellationToken)
    {
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);

        var item = await dbContext.WorkItems
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.Id == workItemId)
            .Select(x => new { x.Id, x.TenantId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(WorkItemNotFound);

        if (upload is null)
        {
            throw FieldError(NoFileMessage);
        }

        var fileName = NameOnly(upload.FileName);
        if (AttachmentRules.WhyRejected(fileName, upload.ContentType, upload.SizeBytes) is { } reason)
        {
            throw FieldError(reason);
        }

        // The file is written first: if saving the record then fails, an unused file is left under a key that is never
        // reused, while the opposite order could leave a record without its file.
        var key = AttachmentRules.StorageKey(item.TenantId, item.Id, fileName, Guid.NewGuid());
        await fileStorage.SaveAsync(upload.Content, key, cancellationToken);

        var attachment = new Attachment
        {
            ProjectId = projectId,
            WorkItemId = item.Id,
            FileName = fileName,
            ContentType = AttachmentRules.ContentTypeFor(fileName)!,
            SizeBytes = upload.SizeBytes,
            StorageKey = key,
        };
        dbContext.Attachments.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.Attachments
            .AsNoTracking()
            .Where(x => x.Id == attachment.Id)
            .Select(x => new AttachmentDto(
                x.Id,
                x.FileName,
                x.ContentType,
                x.SizeBytes,
                dbContext.Users.Where(u => u.Id == x.CreatedById).Select(u => new UserSummaryDto(u.Id, u.FullName)).First(),
                x.CreatedAt))
            .SingleAsync(cancellationToken);
    }

    public async Task<AttachmentFile> OpenAsync(
        int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken)
    {
        await dbContext.GetProjectAsync(projectId, cancellationToken);

        // The company filter applies here: another company's attachment is not found.
        var attachment = await dbContext.Attachments
            .AsNoTracking()
            .Where(x => x.Id == attachmentId && x.WorkItemId == workItemId && x.ProjectId == projectId && x.RemovedAt == null)
            .Select(x => new { x.FileName, x.ContentType, x.StorageKey })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(AttachmentNotFound);

        var content = await fileStorage.OpenReadAsync(attachment.StorageKey, cancellationToken)
            ?? throw new NotFoundException("Dosya bulunamadı.");

        return new AttachmentFile(content, attachment.FileName, attachment.ContentType);
    }

    public async Task RemoveAsync(int projectId, int workItemId, int attachmentId, CancellationToken cancellationToken)
    {
        await dbContext.GetWritableProjectAsync(projectId, cancellationToken);

        var attachment = await dbContext.Attachments
            .SingleOrDefaultAsync(
                x => x.Id == attachmentId && x.WorkItemId == workItemId && x.ProjectId == projectId && x.RemovedAt == null,
                cancellationToken)
            ?? throw new NotFoundException(AttachmentNotFound);

        attachment.RemovedAt = timeProvider.GetUtcNow().UtcDateTime;
        attachment.RemovedById = currentUser.UserId;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Only the file's own name: some browsers send the full path ("C:\Belgeler\Kapsam.pdf"). Both separators are
    /// handled the same on every OS.
    /// </summary>
    public static string NameOnly(string? fileName) =>
        (fileName ?? string.Empty).Split('/', '\\').Last().Trim();

    private static FieldValidationException FieldError(string message) =>
        new(new Dictionary<string, string[]> { [FileField] = [message] });
}
