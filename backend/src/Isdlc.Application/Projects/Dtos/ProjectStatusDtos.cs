using System.ComponentModel.DataAnnotations;
using Isdlc.Application.Common.Models;
using Isdlc.Domain.Projects;

namespace Isdlc.Application.Projects.Dtos;

/// <summary>PUT /projects/{projectId}/status (karar 17b). Rejected and Postponed go through the decision form instead.</summary>
public record ChangeProjectStatusDto
{
    [Required(ErrorMessage = "Durum seçilmelidir.")]
    public ProjectStatus? Status { get; init; }
}

/// <summary>POST /projects/{projectId}/reject — the Talep Ret / Erteleme Formu as a rejection (Onay).</summary>
public record RejectProjectDto
{
    [Required(ErrorMessage = "Karar bilgileri girilmelidir.")]
    public RequestDecisionFormDto? Decision { get; init; }
}

/// <summary>POST /projects/{projectId}/postpone — the form as a postponement, with the re-evaluation date (Onay).</summary>
public record PostponeProjectDto : IValidatableObject
{
    [Required(ErrorMessage = "Karar bilgileri girilmelidir.")]
    public RequestDecisionFormDto? Decision { get; init; }

    /// <summary>Yeniden değerlendirme tarihi: when the request is looked at again.</summary>
    [Required(ErrorMessage = "Yeniden değerlendirme tarihi zorunludur.")]
    public DateOnly? ReevaluationDate { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ReevaluationDate is { } reevaluation && Decision?.DecisionDate is { } decided && reevaluation <= decided)
        {
            yield return new ValidationResult(
                "Yeniden değerlendirme tarihi karar tarihinden sonra olmalıdır.", [nameof(ReevaluationDate)]);
        }
    }
}

/// <summary>
/// POST /projects/{projectId}/resume — takes a postponed or rejected project back (Onay), to a status that takes
/// records: Değerlendirmede by default, or Planlandı / Devam Ediyor.
/// </summary>
public record ResumeProjectDto
{
    public ProjectStatus? Status { get; init; }
}

/// <summary>The Talep Ret / Erteleme Formu without the project's own fields and the re-evaluation date.</summary>
public record RequestDecisionFormDto : IValidatableObject
{
    [Required(ErrorMessage = "Karar tarihi zorunludur.")]
    public DateOnly? DecisionDate { get; init; }

    /// <summary>Kararı veren (kişi / kurul): free text, e.g. "Yazılım Departman Yöneticisi" or "Proje Kurulu".</summary>
    [Required(ErrorMessage = "Kararı veren kişi ya da kurul zorunludur.")]
    [MaxLength(200, ErrorMessage = "Kararı veren en fazla 200 karakter olabilir.")]
    public string? DecidedBy { get; init; }

    /// <summary>One or more reason categories; a repeated one counts once.</summary>
    [Required(ErrorMessage = "En az bir gerekçe kategorisi seçilmelidir.")]
    [MinLength(1, ErrorMessage = "En az bir gerekçe kategorisi seçilmelidir.")]
    public List<DecisionReason>? Reasons { get; init; }

    /// <summary>What "Diğer" means; required when Reasons contains Other, ignored otherwise.</summary>
    [MaxLength(200, ErrorMessage = "Diğer gerekçe en fazla 200 karakter olabilir.")]
    public string? ReasonOther { get; init; }

    [Required(ErrorMessage = "Gerekçe açıklaması zorunludur.")]
    [MaxLength(2000, ErrorMessage = "Gerekçe açıklaması en fazla 2000 karakter olabilir.")]
    public string? Explanation { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Reasons?.Contains(DecisionReason.Other) == true && string.IsNullOrWhiteSpace(ReasonOther))
        {
            yield return new ValidationResult("Diğer gerekçe yazılmalıdır.", [nameof(ReasonOther)]);
        }
    }
}

/// <summary>One filled-in Talep Ret / Erteleme Formu of a project (GET /projects/{projectId}/request-decisions).</summary>
public record RequestDecisionDto(
    int Id,
    RequestDecisionKind Decision,
    DateOnly DecisionDate,
    string DecidedBy,
    IReadOnlyList<DecisionReason> Reasons,
    string? ReasonOther,
    string Explanation,
    DateOnly? ReevaluationDate, // only for a postponement
    UserSummaryDto RecordedBy,  // who filled in the form
    DateTime RecordedAt);
