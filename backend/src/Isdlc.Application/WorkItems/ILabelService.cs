using Isdlc.Application.WorkItems.Dtos;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// The company's labels (karar 5). Everyone reads them; only the company administrator adds and edits them.
/// Contract: docs/work-items.md → 4.5. Errors: 403 not an administrator, 404 label missing, 409 name taken.
/// </summary>
public interface ILabelService
{
    /// <summary>By name; activeOnly leaves out the inactive ones (for giving labels to items).</summary>
    Task<IReadOnlyList<LabelDto>> ListAsync(bool activeOnly, CancellationToken cancellationToken);

    Task<LabelDto> CreateAsync(CreateLabelDto request, CancellationToken cancellationToken);

    Task<LabelDto> UpdateAsync(int id, UpdateLabelDto request, CancellationToken cancellationToken);
}
