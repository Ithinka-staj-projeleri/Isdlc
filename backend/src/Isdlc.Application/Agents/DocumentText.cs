using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Isdlc.Application.Common.Exceptions;

namespace Isdlc.Application.Agents;

/// <summary>
/// The plain text of a document a person uploads for an assistant: .txt and .md as they are, .docx from its paragraphs
/// (tables included, one paragraph per line, list items as "- "). Nothing is kept. No package: a .docx is a zip of XML.
/// </summary>
public static partial class DocumentText
{
    public static readonly IReadOnlyList<string> Extensions = [".txt", ".md", ".docx"];

    public const string UnsupportedMessage = "Yalnızca .txt, .md ve .docx dosyaları okunabilir.";
    public const string UnreadableMessage = "Dosya okunamadı; bozuk ya da farklı biçimde olabilir.";
    public const string EmptyMessage = "Dosyada metin bulunamadı.";

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    /// <summary>word/document.xml larger than this is not opened (a zip bomb, or not a text document).</summary>
    private const long MaxDocumentXmlBytes = 50L * 1024 * 1024;

    /// <summary>The text, trimmed, with at most one empty line in a row. BusinessRuleException (400) when it cannot be read.</summary>
    public static string Read(Stream file, string fileName)
    {
        var text = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".txt" or ".md" => ReadPlain(file),
            ".docx" => ReadDocx(file),
            _ => throw new BusinessRuleException(UnsupportedMessage),
        };

        text = ExtraBlankLines().Replace(text.Replace("\r\n", "\n").Replace('\r', '\n'), "\n\n").Trim();
        return text.Length == 0 ? throw new BusinessRuleException(EmptyMessage) : text;
    }

    private static string ReadPlain(Stream file)
    {
        // UTF-8 with or without a BOM (UTF-16 when it has one); a byte that is not UTF-8 becomes "�" rather than failing.
        using var reader = new StreamReader(file, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static string ReadDocx(Stream file)
    {
        try
        {
            using var zip = new ZipArchive(file, ZipArchiveMode.Read);
            var entry = zip.GetEntry("word/document.xml");
            if (entry is null || entry.Length > MaxDocumentXmlBytes)
            {
                throw new BusinessRuleException(UnreadableMessage);
            }

            using var xml = entry.Open();
            var document = XDocument.Load(xml);
            var lines = document.Descendants(W + "p").Select(Paragraph);
            return string.Join('\n', lines);
        }
        catch (Exception error) when (error is InvalidDataException or XmlException or IOException)
        {
            throw new BusinessRuleException(UnreadableMessage);
        }
    }

    /// <summary>A paragraph's runs in order; a numbered or bulleted paragraph starts with "- ".</summary>
    private static string Paragraph(XElement paragraph)
    {
        var text = new StringBuilder();
        foreach (var run in paragraph.Elements().SelectMany(RunsOf))
        {
            foreach (var part in run.Elements())
            {
                if (part.Name == W + "t")
                {
                    text.Append(part.Value);
                }
                else if (part.Name == W + "tab")
                {
                    text.Append('\t');
                }
                else if (part.Name == W + "br" || part.Name == W + "cr")
                {
                    text.Append('\n');
                }
            }
        }

        var isListItem = paragraph.Element(W + "pPr")?.Element(W + "numPr") is not null;
        return isListItem && text.Length > 0 ? "- " + text : text.ToString();
    }

    /// <summary>Runs directly in the paragraph, and inside hyperlinks, tracked insertions and similar wrappers.</summary>
    private static IEnumerable<XElement> RunsOf(XElement child) =>
        child.Name == W + "r" ? [child]
        : child.Name == W + "pPr" || child.Name == W + "del" ? []
        : child.Elements(W + "r");

    [GeneratedRegex(@"\n[ \t]*\n(?:[ \t]*\n)+")]
    private static partial Regex ExtraBlankLines();
}
