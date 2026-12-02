namespace Isdlc.Application.WorkItems;

/// <summary>
/// Pure rules for work item attachments: which files are accepted and where they are kept.
/// No database or disk access, so every case is unit tested directly. Rules: docs/work-items.md → Dosya depolama,
/// docs/phase-8-plan.md → Kararlar 10–12.
/// </summary>
public static class AttachmentRules
{
    /// <summary>The technical upper limit (karar 12): not shown to the user, only enforced.</summary>
    public const long MaxBytes = 100L * 1024 * 1024;

    public const int MaxFileNameLength = 255;

    public const string UnsupportedTypeMessage = "Yalnızca PDF, Excel ve Word dosyaları eklenebilir.";

    public const string TooLargeMessage = "Dosya en fazla 100 MB olabilir.";

    public const string EmptyMessage = "Dosya boş.";

    public const string FileNameTooLongMessage = "Dosya adı en fazla 255 karakter olabilir.";

    /// <summary>
    /// Accepted extensions and their content type (karar 11). Files with macros (.docm, .xlsm) are not accepted.
    /// The stored content type is always the one here, not what the browser sent.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".doc"] = "application/msword",
        [".xls"] = "application/vnd.ms-excel",
    };

    /// <summary>Sent by browsers that do not know the type; the extension decides then.</summary>
    private static readonly HashSet<string> UnknownContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "",
        "application/octet-stream",
        "binary/octet-stream",
    };

    /// <summary>
    /// Why the file cannot be attached; null when it can. Checked in this order: name, type, emptiness, size.
    /// The type is accepted when the extension is in the list and the content type the browser sent is either the
    /// extension's own type or unknown.
    /// </summary>
    public static string? WhyRejected(string? fileName, string? contentType, long sizeBytes)
    {
        var name = fileName?.Trim() ?? string.Empty;
        if (name.Length > MaxFileNameLength)
        {
            return FileNameTooLongMessage;
        }

        if (ContentTypeFor(name) is not { } expected
            || !(UnknownContentTypes.Contains(contentType?.Trim() ?? string.Empty)
                || string.Equals(contentType?.Trim(), expected, StringComparison.OrdinalIgnoreCase)))
        {
            return UnsupportedTypeMessage;
        }

        if (sizeBytes <= 0)
        {
            return EmptyMessage;
        }

        return sizeBytes > MaxBytes ? TooLargeMessage : null;
    }

    /// <summary>The content type for the file's extension, or null when the extension is not accepted.</summary>
    public static string? ContentTypeFor(string? fileName) =>
        Path.GetExtension(fileName ?? string.Empty) is { Length: > 0 } extension
            && ContentTypes.TryGetValue(extension, out var contentType)
            ? contentType
            : null;

    /// <summary>
    /// Where the file is kept: "{tenantId}/work-items/{workItemId}/{id}{extension}". The user's file name never
    /// enters the path, so a name like "../x.pdf" cannot reach another folder; only its (accepted) extension is kept.
    /// </summary>
    public static string StorageKey(int tenantId, int workItemId, string fileName, Guid id)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!ContentTypes.ContainsKey(extension))
        {
            throw new ArgumentException($"Unsupported extension '{extension}'.", nameof(fileName));
        }

        return $"{tenantId}/work-items/{workItemId}/{id:N}{extension}";
    }
}
