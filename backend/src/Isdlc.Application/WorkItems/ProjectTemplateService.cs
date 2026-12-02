using System.Text.Json;
using System.Text.Json.Serialization;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tenants;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.WorkItems;

public class ProjectTemplateService(IApplicationDbContext dbContext, ICurrentUserService currentUser)
    : IProjectTemplateService
{
    public const string NameTaken = "Bu adla bir proje şablonu zaten var.";

    /// <summary>The stored JSON: camelCase and enum names, the same shape the API sends.</summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<IReadOnlyList<ProjectTemplateListItemDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken)
    {
        RequireSignedIn();

        var templates = await dbContext.ProjectTemplates
            .AsNoTracking()
            .Where(t => !activeOnly || t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        // A company has few templates, so the counts are read from the content here.
        return templates
            .Select(t =>
            {
                var content = Read(t.Content);
                return new ProjectTemplateListItemDto(
                    t.Id, t.Name, t.Description, t.IsActive, content.Milestones.Count, content.WorkItems.Count);
            })
            .ToList();
    }

    public async Task<ProjectTemplateDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        RequireSignedIn();
        return ToDto(await FindAsync(id, tracked: false, cancellationToken));
    }

    public async Task<ProjectTemplateDto> CreateAsync(SaveProjectTemplateDto request, CancellationToken cancellationToken)
    {
        EnsureTenantAdmin();

        var template = new ProjectTemplate();
        await ApplyAsync(template, request.Name!, request.Description, request.Content!, cancellationToken);
        dbContext.ProjectTemplates.Add(template);

        // Two administrators saving the same name at once: the unique index refuses the second.
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(template);
    }

    public async Task<ProjectTemplateDto> UpdateAsync(int id, SaveProjectTemplateDto request, CancellationToken cancellationToken)
    {
        EnsureTenantAdmin();

        var template = await FindAsync(id, tracked: true, cancellationToken);
        await ApplyAsync(template, request.Name!, request.Description, request.Content!, cancellationToken);
        template.IsActive = request.IsActive;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(template);
    }

    public async Task<ProjectTemplateDto> CreateFromProjectAsync(
        int projectId, TemplateFromProjectDto request, CancellationToken cancellationToken)
    {
        EnsureTenantAdmin();

        if (!await dbContext.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            throw new NotFoundException("Proje bulunamadı.");
        }

        var milestones = await dbContext.Milestones.AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.IsActive)
            .OrderBy(m => m.SortOrder)
            .ToListAsync(cancellationToken);
        var milestoneOrder = milestones.Select((m, i) => (m.Id, i)).ToDictionary(x => x.Id, x => x.i);

        // In the list's order: active milestones, then the items without one. Items in an inactive milestone go
        // without one, so the template has no milestone it would not show.
        var items = (await dbContext.WorkItems.AsNoTracking()
                .Include(w => w.Labels)
                .Where(w => w.ProjectId == projectId
                    && w.Status != WorkItemStatus.Canceled && w.Status != WorkItemStatus.Duplicate)
                .ToListAsync(cancellationToken))
            .OrderBy(w => w.MilestoneId is { } id && milestoneOrder.TryGetValue(id, out var order) ? order : int.MaxValue)
            .ThenBy(w => w.SortOrder)
            .ThenBy(w => w.Id)
            .ToList();
        var links = await dbContext.WorkItemDependencies.AsNoTracking()
            .Where(d => d.ProjectId == projectId)
            .Select(d => new WorkItemLink(d.WorkItemId, d.WaitsForId))
            .ToListAsync(cancellationToken);

        var content = ProjectTemplateRules.FromProject(milestones, items, links);
        return await CreateAsync(
            new SaveProjectTemplateDto { Name = request.Name, Description = request.Description, Content = content },
            cancellationToken);
    }

    /// <summary>The stored content; a damaged one reads as empty instead of breaking the list.</summary>
    internal static ProjectTemplateContentDto Read(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ProjectTemplateContentDto>(json, JsonOptions) ?? new ProjectTemplateContentDto();
        }
        catch (JsonException)
        {
            return new ProjectTemplateContentDto();
        }
    }

    private async Task ApplyAsync(
        ProjectTemplate template, string name, string? description, ProjectTemplateContentDto content,
        CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await dbContext.ProjectTemplates.AnyAsync(t => t.Name == trimmed && t.Id != template.Id, cancellationToken))
        {
            throw new ConflictException(NameTaken);
        }

        var labelIds = (await dbContext.Labels.Select(l => l.Id).ToListAsync(cancellationToken)).ToHashSet();
        var errors = ProjectTemplateRules.Validate(content, labelIds);
        if (errors.Count > 0)
        {
            throw new FieldValidationException(errors);
        }

        var json = JsonSerializer.Serialize(content, JsonOptions);
        if (json.Length > ProjectTemplate.MaxContentLength)
        {
            throw new FieldValidationException(new Dictionary<string, string[]>
            {
                ["content"] = ["Şablon çok büyük; aşama ya da görev sayısını azaltın."],
            });
        }

        template.Name = trimmed;
        template.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        template.Content = json;
    }

    private async Task<ProjectTemplate> FindAsync(int id, bool tracked, CancellationToken cancellationToken)
    {
        var query = tracked ? dbContext.ProjectTemplates : dbContext.ProjectTemplates.AsNoTracking();
        return await query.SingleOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Proje şablonu bulunamadı.");
    }

    private static ProjectTemplateDto ToDto(ProjectTemplate t) =>
        new(t.Id, t.Name, t.Description, t.IsActive, Read(t.Content));

    private int RequireSignedIn() =>
        currentUser.UserId ?? throw new ForbiddenException("İşlem yapmak için giriş yapılmalıdır.");

    /// <summary>A Platform Administrator has no company, so is refused like any non-admin.</summary>
    private void EnsureTenantAdmin()
    {
        RequireSignedIn();
        if (!currentUser.IsTenantAdmin || currentUser.TenantId is null)
        {
            throw new ForbiddenException(TenantSettingsService.TenantAdminRequired);
        }
    }
}
