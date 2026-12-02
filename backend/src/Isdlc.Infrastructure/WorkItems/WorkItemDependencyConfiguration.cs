using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class WorkItemDependencyConfiguration : IEntityTypeConfiguration<WorkItemDependency>
{
    public void Configure(EntityTypeBuilder<WorkItemDependency> builder)
    {
        // An item never waits for itself (WorkItemRules.WhyCannotLink); the database refuses it too.
        builder.ToTable(t => t.HasCheckConstraint("CK_WorkItemDependencies_NotSelf", "[WorkItemId] <> [WaitsForId]"));

        builder.HasIndex(x => new { x.WorkItemId, x.WaitsForId }).IsUnique();
        builder.HasIndex(x => x.WaitsForId);
        builder.HasIndex(x => x.ProjectId);

        builder.HasOne(x => x.WorkItem).WithMany(x => x.WaitsFor).HasForeignKey(x => x.WorkItemId);
        builder.HasOne(x => x.WaitsFor).WithMany(x => x.WaitedBy).HasForeignKey(x => x.WaitsForId);

        builder.ConfigureAuditFields();
    }
}
