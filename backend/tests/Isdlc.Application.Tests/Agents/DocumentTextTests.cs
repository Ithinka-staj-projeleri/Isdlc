using System.IO.Compression;
using System.Text;
using Isdlc.Application.Agents;
using Isdlc.Application.Common.Exceptions;

namespace Isdlc.Application.Tests.Agents;

/// <summary>Reading an uploaded .txt, .md or .docx for the template assistant (no database).</summary>
public class DocumentTextTests
{
    private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    /// <summary>A minimal .docx: only word/document.xml with the given body.</summary>
    private static MemoryStream Docx(string body)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open(), Encoding.UTF8);
            writer.Write($"""<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="{W}"><w:body>{body}</w:body></w:document>""");
        }
        stream.Position = 0;
        return stream;
    }

    private static MemoryStream Plain(string text) => new(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray());

    [Fact]
    public void Read_Docx_GivesParagraphsInOrderWithListItemsAndTables()
    {
        using var file = Docx(
            "<w:p><w:r><w:t>Yeni Yazılım Projesi</w:t></w:r></w:p>"
            + "<w:p><w:pPr><w:numPr><w:ilvl w:val=\"0\"/></w:numPr></w:pPr><w:r><w:t xml:space=\"preserve\">Talep </w:t></w:r>"
            + "<w:r><w:t>alınır</w:t></w:r></w:p>"
            + "<w:p><w:hyperlink><w:r><w:t>Teklif</w:t></w:r></w:hyperlink><w:r><w:tab/><w:t>gönderilir</w:t></w:r></w:p>"
            + "<w:tbl><w:tr><w:tc><w:p><w:r><w:t>Sorumlu: Satış</w:t></w:r></w:p></w:tc></w:tr></w:tbl>"
            + "<w:p><w:del><w:r><w:t>silinen</w:t></w:r></w:del><w:r><w:t>Kapanış</w:t></w:r></w:p>");

        var text = DocumentText.Read(file, "Süreç.DOCX");

        Assert.Equal("Yeni Yazılım Projesi\n- Talep alınır\nTeklif\tgönderilir\nSorumlu: Satış\nKapanış", text);
    }

    [Fact]
    public void Read_Markdown_KeepsTheTextAndAtMostOneEmptyLine()
    {
        var text = DocumentText.Read(Plain("# Akış\r\n\r\n\r\n\r\n1. Talep alınır\n2. Onaylanır  \n"), "akis.md");

        Assert.Equal("# Akış\n\n1. Talep alınır\n2. Onaylanır", text);
    }

    [Theory]
    [InlineData("akis.pdf")]
    [InlineData("akis.doc")]
    [InlineData("akis")]
    public void Read_OtherFileTypes_AreRefused(string fileName)
    {
        var error = Assert.Throws<BusinessRuleException>(() => DocumentText.Read(Plain("metin"), fileName));

        Assert.Equal(DocumentText.UnsupportedMessage, error.Message);
    }

    [Fact]
    public void Read_DocxThatIsNotAZip_IsUnreadable()
    {
        var error = Assert.Throws<BusinessRuleException>(() => DocumentText.Read(Plain("bu bir docx değil"), "akis.docx"));

        Assert.Equal(DocumentText.UnreadableMessage, error.Message);
    }

    [Fact]
    public void Read_EmptyFile_IsRefused()
    {
        var error = Assert.Throws<BusinessRuleException>(() => DocumentText.Read(Plain(" \n\n "), "akis.txt"));

        Assert.Equal(DocumentText.EmptyMessage, error.Message);
    }
}
