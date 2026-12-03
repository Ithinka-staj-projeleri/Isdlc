using Isdlc.Domain.Common;

namespace Isdlc.Domain.Projects;

/// <summary>
/// A filled-in Talep Ret / Erteleme Formu (ISDLC-Form-Analiz-007): why a request was rejected or postponed.
/// Written when the project is rejected or postponed (Onay) and never edited; who and when are its audit fields.
/// A request can collect several (postponed, taken back, then rejected). Contract: docs/work-items.md → 4.7.
/// </summary>
public class RequestDecision : AuditableEntity, IAudited, IProjectRecord, ITenantOwned
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;


    public RequestDecisionKind Decision { get; set; }

    public DateOnly DecisionDate { get; set; }

    /// <summary>Kararı veren: a person or a board, as written on the form. Not a system user.</summary>
    public string DecidedBy { get; set; } = string.Empty;

    /// <summary>Gerekçe kategorileri: one or more of the form's ten options.</summary>
    public List<DecisionReason> Reasons { get; set; } = [];

    /// <summary>What "Diğer" means; only when Reasons contains Other.</summary>
    public string? ReasonOther { get; set; }

    /// <summary>Gerekçe açıklaması.</summary>
    public string Explanation { get; set; } = string.Empty;

    /// <summary>Yeniden değerlendirme tarihi: only for a postponement.</summary>
    public DateOnly? ReevaluationDate { get; set; }
}

public enum RequestDecisionKind
{
    Reject,
    Postpone,
}

/// <summary>The reason categories of the Talep Ret / Erteleme Formu, in its order.</summary>
public enum DecisionReason
{
    StrategicMisfit,
    InsufficientValue,
    BudgetConstraint,
    CapacityShortage,
    TechnicalInfeasibility,
    LegalNonCompliance,
    UnacceptableRisk,
    Prioritization,
    InsufficientInformation,
    Other,
}
