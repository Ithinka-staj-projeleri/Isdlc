using Isdlc.Application.WorkItems;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Attachment rules (no database, no disk): accepted types, size and the storage key.
/// Expectations: docs/work-items.md → Dosya depolama; docs/phase-8-plan.md → Kararlar 10–12.
/// </summary>
public class AttachmentRulesTests
{
    private const long OneMb = 1024 * 1024;

    // --- Accepted types (karar 11) ---

    [Theory]
    [InlineData("Kapsam.pdf", "application/pdf")]
    [InlineData("Plan.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("Maliyet.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [InlineData("Eski.doc", "application/msword")]
    [InlineData("Eski.xls", "application/vnd.ms-excel")]
    public void WhyRejected_AcceptedTypeWithItsContentType_IsAccepted(string fileName, string contentType) =>
        Assert.Null(AttachmentRules.WhyRejected(fileName, contentType, OneMb));

    [Theory]
    [InlineData("application/octet-stream")]
    [InlineData("binary/octet-stream")]
    [InlineData("")]
    [InlineData(null)]
    public void WhyRejected_UnknownContentType_TheExtensionDecides(string? contentType)
    {
        Assert.Null(AttachmentRules.WhyRejected("Kapsam.pdf", contentType, OneMb));
        Assert.Equal(AttachmentRules.UnsupportedTypeMessage, AttachmentRules.WhyRejected("Resim.png", contentType, OneMb));
    }

    [Theory]
    [InlineData("KAPSAM.PDF", "application/pdf")]
    [InlineData("Plan.Docx", "APPLICATION/VND.OPENXMLFORMATS-OFFICEDOCUMENT.WORDPROCESSINGML.DOCUMENT")]
    public void WhyRejected_CaseDoesNotMatter(string fileName, string contentType) =>
        Assert.Null(AttachmentRules.WhyRejected(fileName, contentType, OneMb));

    [Theory]
    [InlineData("Resim.png", "image/png")]
    [InlineData("Makrolu.xlsm", "application/vnd.ms-excel.sheet.macroEnabled.12")]
    [InlineData("Makrolu.docm", "application/vnd.ms-word.document.macroEnabled.12")]
    [InlineData("Arsiv.zip", "application/zip")]
    [InlineData("Program.exe", "application/octet-stream")]
    [InlineData("uzantisiz", "application/pdf")]
    [InlineData("", "application/pdf")]
    [InlineData(null, "application/pdf")]
    public void WhyRejected_OtherTypes_AreRefused(string? fileName, string contentType) =>
        Assert.Equal(AttachmentRules.UnsupportedTypeMessage, AttachmentRules.WhyRejected(fileName, contentType, OneMb));

    [Theory]
    [InlineData("Kapsam.pdf", "image/png")]
    [InlineData("Plan.docx", "application/pdf")]
    [InlineData("Fatura.pdf.exe", "application/pdf")]
    public void WhyRejected_ContentTypeNotMatchingTheExtension_IsRefused(string fileName, string contentType) =>
        Assert.Equal(AttachmentRules.UnsupportedTypeMessage, AttachmentRules.WhyRejected(fileName, contentType, OneMb));

    // --- Size (karar 12) ---

    [Fact]
    public void WhyRejected_ExactlyTheLimit_IsAccepted() =>
        Assert.Null(AttachmentRules.WhyRejected("Kapsam.pdf", "application/pdf", AttachmentRules.MaxBytes));

    [Fact]
    public void WhyRejected_OverTheLimit_IsRefused() =>
        Assert.Equal(AttachmentRules.TooLargeMessage,
            AttachmentRules.WhyRejected("Kapsam.pdf", "application/pdf", AttachmentRules.MaxBytes + 1));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WhyRejected_EmptyFile_IsRefused(long sizeBytes) =>
        Assert.Equal(AttachmentRules.EmptyMessage, AttachmentRules.WhyRejected("Kapsam.pdf", "application/pdf", sizeBytes));

    [Fact]
    public void WhyRejected_FileNameTooLong_IsRefused()
    {
        var longName = new string('a', AttachmentRules.MaxFileNameLength - 3) + ".pdf";

        Assert.Equal(AttachmentRules.FileNameTooLongMessage, AttachmentRules.WhyRejected(longName, "application/pdf", OneMb));
        Assert.Null(AttachmentRules.WhyRejected(longName[1..], "application/pdf", OneMb));
    }

    [Fact]
    public void WhyRejected_TypeIsCheckedBeforeSize() =>
        Assert.Equal(AttachmentRules.UnsupportedTypeMessage,
            AttachmentRules.WhyRejected("Resim.png", "image/png", AttachmentRules.MaxBytes + 1));

    // --- Content type ---

    [Fact]
    public void ContentTypeFor_StoresTheListedType_NotWhatTheBrowserSent()
    {
        Assert.Equal("application/pdf", AttachmentRules.ContentTypeFor("Kapsam.PDF"));
        Assert.Null(AttachmentRules.ContentTypeFor("Resim.png"));
        Assert.Null(AttachmentRules.ContentTypeFor(null));
    }

    // --- Storage key ---

    [Fact]
    public void StorageKey_HasTenantWorkItemAndId_WithTheLowercaseExtension()
    {
        var id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        Assert.Equal(
            "7/work-items/42/0f8fad5bd9cb469fa16570867728950e.pdf",
            AttachmentRules.StorageKey(7, 42, "Kapsam Dokümanı.PDF", id));
    }

    [Theory]
    [InlineData("../../../gizli.pdf")]
    [InlineData("..\\..\\gizli.pdf")]
    [InlineData("/etc/passwd.pdf")]
    [InlineData("C:\\Windows\\gizli.pdf")]
    public void StorageKey_NeverContainsTheUsersFileName(string fileName)
    {
        var key = AttachmentRules.StorageKey(1, 2, fileName, Guid.NewGuid());

        Assert.DoesNotContain("..", key);
        Assert.DoesNotContain("gizli", key);
        Assert.DoesNotContain("\\", key);
        Assert.StartsWith("1/work-items/2/", key);
    }

    [Fact]
    public void StorageKey_UnsupportedExtension_Throws() =>
        Assert.Throws<ArgumentException>(() => AttachmentRules.StorageKey(1, 2, "Resim.png", Guid.NewGuid()));
}
