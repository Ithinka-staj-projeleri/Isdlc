using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// The company's project templates (karar 15b): everyone reads them, the company administrator writes them.
/// Contract: docs/work-items.md → ProjectTemplate, 4.6
/// </summary>
public interface IProjectTemplateService
{
    /// <summary>By name; activeOnly for the new project form.</summary>
    Task<IReadOnlyList<ProjectTemplateListItemDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken);

    Task<ProjectTemplateDto> GetAsync(int id, CancellationToken cancellationToken);

    Task<ProjectTemplateDto> CreateAsync(SaveProjectTemplateDto request, CancellationToken cancellationToken);

    Task<ProjectTemplateDto> UpdateAsync(int id, SaveProjectTemplateDto request, CancellationToken cancellationToken);

    /// <summary>A new template from a project's milestones and work items.</summary>
    Task<ProjectTemplateDto> CreateFromProjectAsync(
        int projectId, TemplateFromProjectDto request, CancellationToken cancellationToken);
}
