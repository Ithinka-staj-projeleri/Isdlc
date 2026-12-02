using System.ComponentModel.DataAnnotations;

namespace Isdlc.Application.WorkItems.Dtos;

/// <summary>How many of the milestone's work items are in each status category.</summary>
public record MilestoneCountsDto(int Waiting, int NotStarted, int Started, int Completed, int Canceled);

public record MilestoneDto(
    int Id,
    string Name,
    string? Description,
    DateOnly? TargetDate,
    int SortOrder,
    bool IsActive,
    MilestoneCountsDto Counts);

/// <summary>POST and PUT .../milestones.</summary>
public record SaveMilestoneDto
{
    [Required(ErrorMessage = "Aşama adı zorunludur.")]
    [MaxLength(200, ErrorMessage = "Aşama adı en fazla 200 karakter olabilir.")]
    public string? Name { get; init; }

    [MaxLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Description { get; init; }

    public DateOnly? TargetDate { get; init; }
}

/// <summary>PUT .../milestones/order — every active milestone of the project, in the new order.</summary>
public record MilestoneOrderDto
{
    [Required(ErrorMessage = "Aşamalar gönderilmelidir.")]
    [MinLength(1, ErrorMessage = "Aşamalar gönderilmelidir.")]
    public List<int>? MilestoneIds { get; init; }
}
