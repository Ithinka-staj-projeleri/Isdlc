namespace Isdlc.Domain.WorkItems;

/// <summary>
/// Görevin durumu (Faz 8, karar 3): fixed, the same in every company. Counts and the dashboard look at its category.
/// Contract: docs/phase-8-plan.md → Görevler.
/// </summary>
public enum WorkItemStatus
{
    /// <summary>Bekleyen; a new work item starts here.</summary>
    Backlog,

    /// <summary>Yapılacak.</summary>
    Todo,

    /// <summary>Devam Ediyor.</summary>
    InProgress,

    /// <summary>İncelemede.</summary>
    InReview,

    /// <summary>Tamamlandı.</summary>
    Done,

    /// <summary>İptal Edildi.</summary>
    Canceled,

    /// <summary>Mükerrer.</summary>
    Duplicate,
}

/// <summary>Derived from the status, never stored.</summary>
public enum WorkItemStatusCategory
{
    /// <summary>Bekliyor.</summary>
    Waiting,

    /// <summary>Başlanmadı.</summary>
    NotStarted,

    /// <summary>Başladı.</summary>
    Started,

    /// <summary>Tamamlandı.</summary>
    Completed,

    /// <summary>İptal.</summary>
    Canceled,
}

/// <summary>Görevin önceliği (karar 6): Yok, Acil, Yüksek, Orta, Düşük.</summary>
public enum WorkItemPriority
{
    None,
    Urgent,
    High,
    Medium,
    Low,
}
