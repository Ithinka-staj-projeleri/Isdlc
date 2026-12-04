using System.ComponentModel.DataAnnotations;
using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.Agents.Dtos;

/// <summary>POST /api/v1/agents/template-draft — the company's process text (typed, or read from a file).</summary>
public record DraftTemplateDto
{
    [Required(ErrorMessage = "Süreç metni zorunludur.")]
    [MaxLength(TemplateDraftLimits.MaxSource, ErrorMessage = "Süreç metni en fazla 50000 karakter olabilir.")]
    public string? SourceText { get; init; }
}

/// <summary>
/// A project template drafted from a process text; nothing is saved. Content is in the template editor's shape and passes
/// ProjectTemplateRules.Validate (no labels). Name and description are null when the text gives none.
/// Contract: docs/work-items.md → "Yapay zekâ: metinden şablon taslağı".
/// </summary>
public record TemplateDraftDto(
    string? Name,
    string? Description,
    ProjectTemplateContentDto Content,
    IReadOnlyList<string> Warnings,
    string ModelName);

/// <summary>POST /api/v1/agents/document-text — the text of a .txt, .md or .docx file. Truncated: cut at MaxSource.</summary>
public record DocumentTextDto(string Text, bool Truncated);

public static class TemplateDraftLimits
{
    /// <summary>About 25 pages: the AI service's limit too.</summary>
    public const int MaxSource = 50_000;

    /// <summary>10 MB: a long Word document with images.</summary>
    public const long MaxFileBytes = 10L * 1024 * 1024;
}
