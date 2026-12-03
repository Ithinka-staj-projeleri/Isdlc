using Isdlc.Application.Common.Models;
using Isdlc.Domain.Meetings;
using Isdlc.Domain.Projects;

namespace Isdlc.Application.Audit.Dtos;

/// <summary>What happened; the order also breaks ties between events at the same moment.</summary>
public enum TimelineEventKind
{
    Created,

    /// <summary>The project moved to another status (Faz 8); Status is the new one.</summary>
    Status,
    Meeting,
    Decision,
    RequirementApproved,
    RiskClosed,

    /// <summary>A work item became Tamamlandı (Faz 8).</summary>
    WorkItemCompleted,
}

/// <summary>
/// One event on a project's timeline (GET /api/v1/projects/{projectId}/timeline). Contract: docs/audit-api.md → Zaman çizelgesi.
/// RecordCode: the project code for Created and Status, otherwise the record's code (GRV-003, TT-002...).
/// DateOnly: only the day is known (a meeting); the screen does not show a time.
/// </summary>
public record TimelineEventDto(
    TimelineEventKind Kind,
    DateTime OccurredAt,
    bool DateOnly,
    UserSummaryDto PerformedBy,
    int? RecordId,
    string RecordCode,
    string Title,
    ProjectStatus? Status, // only for Status: the new status
    MeetingType? MeetingType,
    string? Note);
