using Isdlc.Application.Common.Models;

namespace Isdlc.Application.WorkItems.Dtos;

/// <summary>An attachment as the work item lists it; the storage key is never sent (docs/work-items.md → 5).</summary>
public record AttachmentDto(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    UserSummaryDto CreatedBy,
    DateTime CreatedAt);

/// <summary>An uploaded file as the API hands it to the service; null when the request had no file.</summary>
public record AttachmentUpload(string? FileName, string? ContentType, long SizeBytes, Stream Content);

/// <summary>A file to download: the caller disposes <paramref name="Content"/>.</summary>
public record AttachmentFile(Stream Content, string FileName, string ContentType);
