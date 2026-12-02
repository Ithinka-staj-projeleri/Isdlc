using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class WorkItemAssigneeConfiguration : IEntityTypeConfiguration<WorkItemAssignee>
{
    public void Configure(EntityTypeBuilder<WorkItemAssignee> builder)
    {
        builder.HasIndex(x => new { x.WorkItemId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);

        builder.HasOne(x => x.WorkItem).WithMany(x => x.Assignees).HasForeignKey(x => x.WorkItemId);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);

        builder.ConfigureAuditFields();
    }
}
