namespace Isdlc.Application.Common.Interfaces;

/// <summary>
/// Where uploaded files are kept (work item attachments, Faz 8 · B3). Today a folder on the API's disk
/// (LocalFileStorage); the interface lets it move to blob storage later. Rules: docs/work-items.md → Dosya depolama.
/// A key is a relative path built by the application (AttachmentRules.StorageKey), never the user's file name.
/// Files are not deleted: a removed attachment only marks its record.
/// </summary>
public interface IFileStorage
{
    /// <summary>Writes the content under the key. A key that already exists is refused (keys are never reused).</summary>
    Task SaveAsync(Stream content, string key, CancellationToken cancellationToken);

    /// <summary>The file for reading, or null when there is none. The caller disposes the stream.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken);
}
