using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Projects;
using Isdlc.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.Common;

/// <summary>The project fields a project record (open issue, meeting, ...) needs.</summary>
public record ProjectRef(int Id, string Code);

/// <summary>
/// Shared checks for project records (docs/data-model.md → "Proje kayıtları"): they can be read on any project but
/// written only on one whose status takes records: Değerlendirmede, Planlandı, Devam Ediyor (docs/work-items.md → 3.5).
/// </summary>
public static class ProjectAccess
{
    public const string NotWritableMessage = "Proje bu durumda kayıt almıyor; kayıt eklenemez veya değiştirilemez.";

    /// <summary>404 when the project does not exist.</summary>
    public static async Task<ProjectRef> GetProjectAsync(
        this IApplicationDbContext dbContext, int projectId, CancellationToken cancellationToken) =>
        await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => new ProjectRef(p.Id, p.Code))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Proje bulunamadı.");

    /// <summary>404 when the project does not exist, 409 when its status takes no records.</summary>
    public static async Task<ProjectRef> GetWritableProjectAsync(
        this IApplicationDbContext dbContext, int projectId, CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => new { p.Id, p.Code, p.Status })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Proje bulunamadı.");

        if (!ProjectStatusRules.TakesRecords(project.Status))
        {
            throw new ConflictException(NotWritableMessage);
        }

        return new ProjectRef(project.Id, project.Code);
    }
}
