using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tenants;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.WorkItems;

public class LabelService(IApplicationDbContext dbContext, ICurrentUserService currentUser) : ILabelService
{
    public const string NameTaken = "Bu adla bir etiket zaten var.";

    public async Task<IReadOnlyList<LabelDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken)
    {
        RequireSignedIn();

        return await dbContext.Labels
            .AsNoTracking()
            .Where(l => !activeOnly || l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new LabelDto(l.Id, l.Name, l.Color, l.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<LabelDto> CreateAsync(CreateLabelDto request, CancellationToken cancellationToken)
    {
        EnsureTenantAdmin();

        var label = new Label();
        await ApplyAsync(label, request, cancellationToken);
        dbContext.Labels.Add(label);

        // Two administrators adding the same name at once: the unique index refuses the second.
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LabelDto(label.Id, label.Name, label.Color, label.IsActive);
    }

    public async Task<LabelDto> UpdateAsync(int id, UpdateLabelDto request, CancellationToken cancellationToken)
    {
        EnsureTenantAdmin();

        var label = await dbContext.Labels.SingleOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException("Etiket bulunamadı.");

        await ApplyAsync(label, request, cancellationToken);
        // [Required] on the DTO guarantees a value.
        label.IsActive = request.IsActive!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LabelDto(label.Id, label.Name, label.Color, label.IsActive);
    }

    private async Task ApplyAsync(Label label, CreateLabelDto request, CancellationToken cancellationToken)
    {
        // [Required] and [RegularExpression] on the DTO guarantee these values.
        var name = request.Name!.Trim();
        if (await dbContext.Labels.AnyAsync(l => l.Name == name && l.Id != label.Id, cancellationToken))
        {
            throw new ConflictException(NameTaken);
        }

        label.Name = name;
        label.Color = request.Color!.ToUpperInvariant();
    }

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
