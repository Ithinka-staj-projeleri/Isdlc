using System.Text;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.Projects;
using Isdlc.Domain.Tenants;
using Isdlc.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Work item attachments and file storage (Faz 8 · B3) against their contract (docs/work-items.md → 4.4, 6) on a real
/// database: the edges the module's own tests leave out. Which project statuses allow downloading and removing,
/// another company's attachment on every endpoint, a refused file leaving nothing on disk, file names that try to leave
/// the folder and a record whose file is gone. Every test creates its own project and uses its own temporary folder.
/// Cross test (PLANNING.md): Baran → Dide's modules.
/// </summary>
[Collection("Database")]
public sealed class AttachmentCrossTests(DatabaseFixture database) : IDisposable
{
    private const string Pdf = "application/pdf";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "isdlc-attachment-cross", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private LocalFileStorage Storage => new(_root);

    private async Task<T> AsAsync<T>(Func<IAttachmentService, Task<T>> action, int? tenantId = null)
    {
        var userId = tenantId is null ? await TestProjects.UserIdAsync(database, TestProjects.Analyst) : (int?)null;
        await using var scope = tenantId is null ? database.CreateScope() : database.CreateScope(tenantId.Value);
        var service = new AttachmentService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
            Storage,
            tenantId is null ? new TestUser(userId) : new TestUser(null, tenantId.Value),
            TimeProvider.System);
        return await action(service);
    }

    private Task AsAsync(Func<IAttachmentService, Task> action, int? tenantId = null) =>
        AsAsync(async s =>
        {
            await action(s);
            return true;
        }, tenantId);

    private static AttachmentUpload File(string fileName, string? contentType = Pdf, long? sizeBytes = null)
    {
        var bytes = Encoding.UTF8.GetBytes("içerik");
        return new AttachmentUpload(fileName, contentType, sizeBytes ?? bytes.Length, new MemoryStream(bytes));
    }

    private Task<AttachmentDto> UploadAsync(int projectId, int workItemId, AttachmentUpload upload) =>
        AsAsync(s => s.UploadAsync(projectId, workItemId, upload, CancellationToken.None));

    private async Task<(int ProjectId, int WorkItemId)> NewItemAsync()
    {
        var projectId = await TestProjects.CreateAsync(database);
        return (projectId, await TestWorkItems.CreateAsync(database, projectId));
    }

    private async Task<string> StorageKeyAsync(int attachmentId)
    {
        await using var scope = database.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Attachments
            .AsNoTracking().Where(a => a.Id == attachmentId).Select(a => a.StorageKey).SingleAsync();
    }

    private int FilesOnDisk() =>
        Directory.Exists(_root) ? Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Length : 0;

    // --- Refused files ---

    [Theory]
    [InlineData("Kapsam.pdf", "text/html")]
    [InlineData("Kapsam.pdf", "image/png")]
    [InlineData("Makro.docm", "application/vnd.ms-word.document.macroEnabled.12")]
    [InlineData("Makro.xlsm", "application/octet-stream")]
    [InlineData("Kapsam.pdf.exe", "application/octet-stream")]
    [InlineData("Kapsam", "application/octet-stream")]
    [InlineData("Kapsam.pdf.", Pdf)]
    public async Task Upload_TypeNotAccepted_IsRefusedAndLeavesNoFile(string fileName, string contentType)
    {
        var (projectId, workItemId) = await NewItemAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            UploadAsync(projectId, workItemId, File(fileName, contentType)));

        Assert.Equal(AttachmentRules.UnsupportedTypeMessage, Assert.Single(error.Errors[AttachmentService.FileField]));
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task Upload_OverTheLimit_IsRefusedAndLeavesNoFile()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            UploadAsync(projectId, workItemId, File("Büyük.pdf", sizeBytes: AttachmentRules.MaxBytes + 1)));

        Assert.Equal(AttachmentRules.TooLargeMessage, Assert.Single(error.Errors[AttachmentService.FileField]));
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task Upload_ProjectThatTakesNoRecords_LeavesNoFile()
    {
        var (projectId, workItemId) = await NewItemAsync();
        await TestProjects.SetStatusAsync(database, projectId, ProjectStatus.Postponed);

        await Assert.ThrowsAsync<ConflictException>(() => UploadAsync(projectId, workItemId, File("Kapsam.pdf")));

        Assert.Equal(0, FilesOnDisk());
    }

    // --- Accepted files ---

    [Theory]
    [InlineData("Rapor.XLSX", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx")]
    [InlineData("Eski.doc", "binary/octet-stream", ".doc")]
    [InlineData("Eski.xls", "", ".xls")]
    [InlineData("Kapsam.PDF", "APPLICATION/PDF", ".pdf")]
    public async Task Upload_AcceptedType_StoresTheListedTypeAndALowercaseExtension(
        string fileName, string contentType, string extension)
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await UploadAsync(projectId, workItemId, File(fileName, contentType));

        Assert.Equal(fileName, created.FileName);
        Assert.Equal(AttachmentRules.ContentTypes[extension], created.ContentType);
        Assert.EndsWith(extension, await StorageKeyAsync(created.Id), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../../../Gizli.pdf", "Gizli.pdf")]
    [InlineData(@"..\..\Windows\Gizli.pdf", "Gizli.pdf")]
    [InlineData("/etc/Gizli.pdf", "Gizli.pdf")]
    [InlineData("C:Gizli.pdf", "C:Gizli.pdf")]
    public async Task Upload_NameThatTriesToLeaveTheFolder_StaysUnderTheWorkItemsKey(string sent, string kept)
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await UploadAsync(projectId, workItemId, File(sent));

        Assert.Equal(kept, created.FileName);
        var key = await StorageKeyAsync(created.Id);
        Assert.StartsWith($"{Tenant.IthinkaId}/work-items/{workItemId}/", key, StringComparison.Ordinal);
        Assert.DoesNotContain("Gizli", key, StringComparison.Ordinal);
        var file = Assert.Single(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.StartsWith(Path.GetFullPath(_root), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Upload_SameNameTwice_KeepsBothUnderDifferentKeys()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var first = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        var second = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));

        Assert.NotEqual(await StorageKeyAsync(first.Id), await StorageKeyAsync(second.Id));
        Assert.Equal(2, FilesOnDisk());
    }

    // --- Project status ---

    [Theory]
    [InlineData(ProjectStatus.Closed)]
    [InlineData(ProjectStatus.Postponed)]
    [InlineData(ProjectStatus.Rejected)]
    public async Task Open_ProjectThatTakesNoRecords_StillDownloads(ProjectStatus status)
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        await TestProjects.SetStatusAsync(database, projectId, status);

        var file = await AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None));

        await file.Content.DisposeAsync();
        Assert.Equal("Kapsam.pdf", file.FileName);
    }

    [Fact]
    public async Task Remove_ProjectThatTakesNoRecords_IsRefusedAndKeepsTheAttachment()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        await TestProjects.SetStatusAsync(database, projectId, ProjectStatus.Closed);

        await Assert.ThrowsAsync<ConflictException>(() =>
            AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None)));

        var file = await AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None));
        await file.Content.DisposeAsync();
    }

    // --- Another company ---

    [Fact]
    public async Task Upload_FromAnotherCompany_IsNotFoundAndLeavesNoFile()
    {
        var (projectId, workItemId) = await NewItemAsync();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.UploadAsync(projectId, workItemId, File("Kapsam.pdf"), CancellationToken.None),
                database.DenemeId));

        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task Remove_FromAnotherCompany_IsNotFoundAndKeepsTheAttachment()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None), database.DenemeId));

        var file = await AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None));
        await file.Content.DisposeAsync();
    }

    [Fact]
    public async Task Upload_AnotherCompanysAttachment_IsKeptUnderItsOwnCompanyFolder()
    {
        var projectId = await TestProjects.CreateAsync(database, tenantId: database.DenemeId);
        var workItemId = await TestWorkItems.CreateAsync(database, projectId, tenantId: database.DenemeId);

        var created = await AsAsync(
            s => s.UploadAsync(projectId, workItemId, File("Kapsam.pdf"), CancellationToken.None), database.DenemeId);

        await using var scope = database.CreateScope(database.DenemeId);
        var key = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Attachments
            .AsNoTracking().Where(a => a.Id == created.Id).Select(a => a.StorageKey).SingleAsync();
        Assert.StartsWith($"{database.DenemeId}/work-items/{workItemId}/", key, StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None)));
    }

    // --- Record and file out of step ---

    [Fact]
    public async Task Open_FileMissingOnDisk_IsNotFound()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        foreach (var path in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
        {
            System.IO.File.Delete(path);
        }

        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None)));
        Assert.Equal("Dosya bulunamadı.", error.Message);
    }

    [Fact]
    public async Task Remove_ThroughAnotherWorkItem_IsNotFoundAndKeepsTheAttachment()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var otherItemId = await TestWorkItems.CreateAsync(database, projectId);
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.RemoveAsync(projectId, otherItemId, created.Id, CancellationToken.None)));

        var file = await AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None));
        await file.Content.DisposeAsync();
    }
}
