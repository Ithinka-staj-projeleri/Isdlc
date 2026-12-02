using System.Text;
using Isdlc.Application.Audit;
using Isdlc.Application.Audit.Dtos;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Common.Models;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.Audit;
using Isdlc.Domain.Projects;
using Isdlc.Domain.Tenants;
using Isdlc.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Work item attachments on a real database, with the files in a temporary folder that the test class deletes.
/// Every test creates its own project and work item. Expectations: docs/work-items.md → 4.4, 6; plan kararlar 9–13a.
/// </summary>
[Collection("Database")]
public sealed class AttachmentServiceTests(DatabaseFixture database) : IDisposable
{
    private const string Pdf = "application/pdf";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "isdlc-attachment-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private LocalFileStorage Storage => new(_root);

    /// <summary>The service as the analyst (or another user) would call it; tenantId runs it as another company.</summary>
    private async Task<T> AsAsync<T>(
        Func<IAttachmentService, Task<T>> action, string email = TestProjects.Analyst, int? tenantId = null)
    {
        var userId = tenantId is null ? await TestProjects.UserIdAsync(database, email) : (int?)null;
        await using var scope = tenantId is null ? database.CreateScope() : database.CreateScope(tenantId.Value);
        var service = new AttachmentService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
            Storage,
            tenantId is null ? new TestUser(userId) : new TestUser(null, tenantId.Value),
            TimeProvider.System);
        return await action(service);
    }

    private Task AsAsync(Func<IAttachmentService, Task> action, string email = TestProjects.Analyst, int? tenantId = null) =>
        AsAsync(async s =>
        {
            await action(s);
            return true;
        }, email, tenantId);

    private static AttachmentUpload File(string fileName, string text = "içerik", string? contentType = Pdf)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new AttachmentUpload(fileName, contentType, bytes.Length, new MemoryStream(bytes));
    }

    private Task<AttachmentDto> UploadAsync(int projectId, int workItemId, AttachmentUpload upload) =>
        AsAsync(s => s.UploadAsync(projectId, workItemId, upload, CancellationToken.None));

    private async Task<(int ProjectId, int WorkItemId)> NewItemAsync(ProjectStatus status = ProjectStatus.Active)
    {
        var projectId = await TestProjects.CreateAsync(database);
        var workItemId = await TestWorkItems.CreateAsync(database, projectId);
        if (status != ProjectStatus.Active)
        {
            await using var scope = database.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var project = await db.Projects.SingleAsync(p => p.Id == projectId);
            project.Status = status;
            await db.SaveChangesAsync();
        }

        return (projectId, workItemId);
    }

    private async Task<WorkItemDto> WorkItemAsync(int projectId, int workItemId)
    {
        await using var scope = database.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IWorkItemService>();
        return await service.GetAsync(projectId, workItemId, CancellationToken.None);
    }

    private async Task<int> AttachmentCountInListAsync(int projectId, int workItemId)
    {
        await using var scope = database.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IWorkItemService>();
        var list = await service.ListAsync(
            projectId, new WorkItemFilter(), new PageRequest { Page = 1, PageSize = 100 }, CancellationToken.None);
        return list.Items.Single(x => x.Id == workItemId).AttachmentCount;
    }

    private static async Task<string> ReadAsync(Stream stream)
    {
        await using (stream)
        {
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }
    }

    private static void AssertFileError(FieldValidationException error, string message)
    {
        Assert.Equal(AttachmentService.FileField, Assert.Single(error.Errors).Key);
        Assert.Equal(message, Assert.Single(error.Errors[AttachmentService.FileField]));
    }

    // --- Upload ---

    [Fact]
    public async Task Upload_Pdf_IsListedOnTheWorkItemWithItsUploader()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var analystId = await TestProjects.UserIdAsync(database, TestProjects.Analyst);

        var created = await UploadAsync(projectId, workItemId, File("Kapsam Dokümanı.pdf"));

        Assert.Equal("Kapsam Dokümanı.pdf", created.FileName);
        Assert.Equal(Pdf, created.ContentType);
        Assert.Equal(Encoding.UTF8.GetByteCount("içerik"), created.SizeBytes);
        Assert.Equal(analystId, created.CreatedBy.Id);

        var item = await WorkItemAsync(projectId, workItemId);
        Assert.Equal(created, Assert.Single(item.Attachments));
        Assert.Equal(1, await AttachmentCountInListAsync(projectId, workItemId));
    }

    [Fact]
    public async Task Upload_KeepsTheFileUnderAKeyWithoutTheUsersName()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await UploadAsync(projectId, workItemId, File("Gizli Teklif.pdf", "teklif"));

        await using var scope = database.CreateScope();
        var key = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Attachments
            .Where(a => a.Id == created.Id).Select(a => a.StorageKey).SingleAsync();
        Assert.StartsWith($"{Tenant.IthinkaId}/work-items/{workItemId}/", key);
        Assert.DoesNotContain("Gizli", key);
        Assert.Equal("teklif", await ReadAsync((await Storage.OpenReadAsync(key, CancellationToken.None))!));
    }

    [Theory]
    [InlineData("application/octet-stream")]
    [InlineData(null)]
    public async Task Upload_UnknownBrowserType_StoresTheExtensionsType(string? contentType)
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await UploadAsync(projectId, workItemId, File("Maliyet.xlsx", contentType: contentType));

        Assert.Equal(AttachmentRules.ContentTypes[".xlsx"], created.ContentType);
    }

    [Fact]
    public async Task Upload_FullPathFromTheBrowser_KeepsOnlyTheName()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await UploadAsync(projectId, workItemId, File(@"C:\Belgeler\Proje\Plan.docx", contentType: null));

        Assert.Equal("Plan.docx", created.FileName);
    }

    [Fact]
    public async Task Upload_UnsupportedType_IsRefusedOnTheFileField()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            UploadAsync(projectId, workItemId, File("Resim.png", contentType: "image/png")));

        AssertFileError(error, AttachmentRules.UnsupportedTypeMessage);
        Assert.Empty((await WorkItemAsync(projectId, workItemId)).Attachments);
        Assert.False(Directory.Exists(_root));
    }

    [Fact]
    public async Task Upload_EmptyFile_IsRefused()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            UploadAsync(projectId, workItemId, File("Bos.pdf", text: "")));

        AssertFileError(error, AttachmentRules.EmptyMessage);
    }

    [Fact]
    public async Task Upload_NoFile_IsRefused()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            AsAsync(s => s.UploadAsync(projectId, workItemId, null, CancellationToken.None)));

        AssertFileError(error, AttachmentService.NoFileMessage);
    }

    [Fact]
    public async Task Upload_WorkItemOfAnotherProject_IsNotFound()
    {
        var (_, workItemId) = await NewItemAsync();
        var (otherProjectId, _) = await NewItemAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => UploadAsync(otherProjectId, workItemId, File("Kapsam.pdf")));
    }

    [Fact]
    public async Task Upload_ProjectThatTakesNoRecords_IsRefused()
    {
        var (projectId, workItemId) = await NewItemAsync(ProjectStatus.Closed);

        await Assert.ThrowsAsync<ConflictException>(() => UploadAsync(projectId, workItemId, File("Kapsam.pdf")));
    }

    [Fact]
    public async Task Upload_AnyoneInTheCompany_MayAdd()
    {
        var (projectId, workItemId) = await NewItemAsync();

        var created = await AsAsync(
            s => s.UploadAsync(projectId, workItemId, File("Test Planı.docx", contentType: null), CancellationToken.None),
            TestProjects.Developer);

        Assert.Equal("Test Planı.docx", created.FileName);
    }

    // --- Download ---

    [Fact]
    public async Task Open_ReturnsTheContentWithItsNameAndType()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Sözleşme.pdf", "imzalı"));

        var file = await AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None));

        Assert.Equal("Sözleşme.pdf", file.FileName);
        Assert.Equal(Pdf, file.ContentType);
        Assert.Equal("imzalı", await ReadAsync(file.Content));
    }

    [Fact]
    public async Task Open_ThroughAnotherWorkItem_IsNotFound()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var otherItemId = await TestWorkItems.CreateAsync(database, projectId);
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.OpenAsync(projectId, otherItemId, created.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task Open_FromAnotherCompany_IsNotFound()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None), tenantId: database.DenemeId));
    }

    // --- Remove (karar 13a) ---

    [Fact]
    public async Task Remove_HidesTheAttachmentButKeepsItsRecordAndFile()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Yanlış.pdf"));
        var developerId = await TestProjects.UserIdAsync(database, TestProjects.Developer);

        await AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None), TestProjects.Developer);

        Assert.Empty((await WorkItemAsync(projectId, workItemId)).Attachments);
        Assert.Equal(0, await AttachmentCountInListAsync(projectId, workItemId));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.OpenAsync(projectId, workItemId, created.Id, CancellationToken.None)));

        await using var scope = database.CreateScope();
        var record = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Attachments
            .AsNoTracking().SingleAsync(a => a.Id == created.Id);
        Assert.NotNull(record.RemovedAt);
        Assert.Equal(developerId, record.RemovedById);
        Assert.True(await Storage.ExistsAsync(record.StorageKey, CancellationToken.None));
    }

    [Fact]
    public async Task Remove_Twice_IsNotFound()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        await AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task WorkItem_ListsOnlyAttachmentsNotRemoved_NewestFirst()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var first = await UploadAsync(projectId, workItemId, File("Bir.pdf"));
        var second = await UploadAsync(projectId, workItemId, File("Iki.pdf"));
        var third = await UploadAsync(projectId, workItemId, File("Uc.pdf"));
        await AsAsync(s => s.RemoveAsync(projectId, workItemId, second.Id, CancellationToken.None));

        var item = await WorkItemAsync(projectId, workItemId);

        Assert.Equal([third.Id, first.Id], item.Attachments.Select(a => a.Id));
        Assert.Equal(2, await AttachmentCountInListAsync(projectId, workItemId));
    }

    // --- History (docs/work-items.md → 8) ---

    [Fact]
    public async Task History_OfTheWorkItem_ShowsAddedAndRemovedAttachmentsByName_WithoutTheStorageKey()
    {
        var (projectId, workItemId) = await NewItemAsync();
        var otherItemId = await TestWorkItems.CreateAsync(database, projectId);
        var created = await UploadAsync(projectId, workItemId, File("Kapsam.pdf"));
        await UploadAsync(projectId, otherItemId, File("Baska.pdf"));
        await AsAsync(s => s.RemoveAsync(projectId, workItemId, created.Id, CancellationToken.None));

        await using var scope = database.CreateScope();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditService>();
        var history = await audit.ListProjectLogAsync(
            projectId, new AuditLogFilter { WorkItemId = workItemId }, new PageRequest { Page = 1, PageSize = 100 },
            CancellationToken.None);

        var rows = history.Items.Where(r => r.EntityType == "Attachment").ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal("Kapsam.pdf", r.RecordCode));
        Assert.Contains(rows, r => r.Action == AuditAction.Created);
        Assert.Contains(rows, r => r.Changes.Any(c => c.Field == "RemovedAt" && c.NewValue != null));
        Assert.DoesNotContain(history.Items.SelectMany(r => r.Changes), c => c.Field == "StorageKey");
    }

    // --- File name ---

    [Theory]
    [InlineData(@"C:\Belgeler\Kapsam.pdf", "Kapsam.pdf")]
    [InlineData("/home/dide/Kapsam.pdf", "Kapsam.pdf")]
    [InlineData("  Kapsam.pdf ", "Kapsam.pdf")]
    [InlineData(null, "")]
    public void NameOnly_KeepsOnlyTheFilesOwnName(string? sent, string expected) =>
        Assert.Equal(expected, AttachmentService.NameOnly(sent));
}
