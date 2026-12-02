using Isdlc.Application.Common.Interfaces;

namespace Isdlc.Infrastructure.Storage;

/// <summary>
/// Keeps files in a folder on the API's disk (Faz 8 · B3; docs/work-items.md → Dosya depolama). The folder comes from
/// Storage:RootPath; empty means "App_Data/files" next to the running API. The folder is never served directly:
/// files reach the browser only through the API, after the record has passed the company filter.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private const int BufferSize = 81920;

    private readonly string _root;

    public LocalFileStorage(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("The storage folder is not set.", nameof(rootPath));
        }

        _root = Path.GetFullPath(rootPath);
    }

    /// <summary>The folder files are kept in (full path).</summary>
    public string Root => _root;

    public async Task SaveAsync(Stream content, string key, CancellationToken cancellationToken)
    {
        var path = PathFor(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            // CreateNew: a key is never written twice, so an existing file is never overwritten.
            await using var file = new FileStream(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
            await content.CopyToAsync(file, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // A cancelled upload leaves no half-written file behind.
            TryDelete(path);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        var path = PathFor(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult(File.Exists(PathFor(key)));

    /// <summary>
    /// The full path of a key. Keys are built by the application, but they are still checked here: a key must be a
    /// relative path with "/" separators, no ":" and no "." or ".." parts, and the result must stay inside the root
    /// folder. The same on Windows and Linux (CI runs on Linux).
    /// </summary>
    private string PathFor(string key)
    {
        if (string.IsNullOrWhiteSpace(key)
            || key.Contains('\\')
            // A drive ("C:") is not a rooted path on Linux, and ":" opens a stream name on Windows.
            || key.Contains(':')
            || key.StartsWith('/')
            || Path.IsPathRooted(key)
            || key.Split('/').Any(part => part is "" or "." or ".."))
        {
            throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));
        }

        var path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));
        }

        return path;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Best effort: the key is never reused, so a leftover file is only unused space.
        }
    }
}
