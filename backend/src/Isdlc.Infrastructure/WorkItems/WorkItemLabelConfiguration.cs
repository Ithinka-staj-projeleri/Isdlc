using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class WorkItemLabelConfiguration : IEntityTypeConfiguration<WorkItemLabel>
{
    public void Configure(EntityTypeBuilder<WorkItemLabel> builder)
    {
        builder.HasIndex(x => new { x.WorkItemId, x.LabelId }).IsUnique();
        builder.HasIndex(x => x.LabelId);

        builder.HasOne(x => x.WorkItem).WithMany(x => x.Labels).HasForeignKey(x => x.WorkItemId);
        builder.HasOne(x => x.Label).WithMany().HasForeignKey(x => x.LabelId);

        builder.ConfigureAuditFields();
    }
}
