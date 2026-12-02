using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class MilestoneConfiguration : IEntityTypeConfiguration<Milestone>
{
    public void Configure(EntityTypeBuilder<Milestone> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(2000);

        builder.HasIndex(x => new { x.ProjectId, x.SortOrder });

        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId);

        builder.ConfigureAuditFields();
    }
}
