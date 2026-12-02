using System.Text;
using Isdlc.Infrastructure.Storage;

namespace Isdlc.Application.Tests.Storage;

/// <summary>
/// The disk storage of uploaded files, in a temporary folder that each test deletes.
/// Expectations: docs/work-items.md → Dosya depolama.
/// </summary>
public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "isdlc-storage-tests", Guid.NewGuid().ToString("N"));

    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests() => _storage = new LocalFileStorage(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    private static async Task<string> ReadAsync(Stream stream)
    {
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    [Fact]
    public async Task SaveAsync_ThenOpenReadAsync_ReturnsTheSameContent()
    {
        await _storage.SaveAsync(Content("kapsam"), "1/work-items/5/abc.pdf", CancellationToken.None);

        await using var stream = await _storage.OpenReadAsync("1/work-items/5/abc.pdf", CancellationToken.None);

        Assert.NotNull(stream);
        Assert.Equal("kapsam", await ReadAsync(stream));
    }

    [Fact]
    public async Task SaveAsync_WritesUnderTheRootFolder_InTheKeysFolders()
    {
        await _storage.SaveAsync(Content("x"), "3/work-items/9/def.xlsx", CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(_root, "3", "work-items", "9", "def.xlsx")));
    }

    [Fact]
    public async Task SaveAsync_ExistingKey_IsRefusedAndTheFileIsKept()
    {
        await _storage.SaveAsync(Content("ilk"), "1/work-items/5/abc.pdf", CancellationToken.None);

        await Assert.ThrowsAsync<IOException>(() =>
            _storage.SaveAsync(Content("ikinci"), "1/work-items/5/abc.pdf", CancellationToken.None));

        await using var stream = await _storage.OpenReadAsync("1/work-items/5/abc.pdf", CancellationToken.None);
        Assert.Equal("ilk", await ReadAsync(stream!));
    }

    [Fact]
    public async Task SaveAsync_Cancelled_LeavesNoFile()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _storage.SaveAsync(Content("yarım"), "1/work-items/5/abc.pdf", cancellation.Token));

        Assert.False(await _storage.ExistsAsync("1/work-items/5/abc.pdf", CancellationToken.None));
    }

    [Fact]
    public async Task OpenReadAsync_MissingFile_ReturnsNull()
    {
        Assert.Null(await _storage.OpenReadAsync("1/work-items/5/yok.pdf", CancellationToken.None));
        Assert.False(await _storage.ExistsAsync("1/work-items/5/yok.pdf", CancellationToken.None));
    }

    [Theory]
    [InlineData("../disarida.pdf")]
    [InlineData("1/../../disarida.pdf")]
    [InlineData("1/./a.pdf")]
    [InlineData("1//a.pdf")]
    [InlineData("/1/a.pdf")]
    [InlineData("1\\a.pdf")]
    [InlineData("C:/Windows/a.pdf")]
    [InlineData("1/a.pdf:gizli")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task AKeyLeavingTheRootOrNotRelative_IsRefused(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.SaveAsync(Content("x"), key, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(key, CancellationToken.None));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(_root)!, "disarida.pdf")));
    }

    [Fact]
    public void Constructor_EmptyRoot_Throws() =>
        Assert.Throws<ArgumentException>(() => new LocalFileStorage(" "));
}
