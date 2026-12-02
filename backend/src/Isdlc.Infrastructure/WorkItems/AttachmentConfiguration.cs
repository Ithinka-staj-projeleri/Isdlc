using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.StorageKey).HasMaxLength(300);

        // A key is written once; two records never point at the same file.
        builder.HasIndex(x => x.StorageKey).IsUnique();
        builder.HasIndex(x => x.WorkItemId);

        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId);
        builder.HasOne(x => x.WorkItem).WithMany(x => x.Attachments).HasForeignKey(x => x.WorkItemId);
        builder.HasOne(x => x.RemovedBy).WithMany().HasForeignKey(x => x.RemovedById);

        builder.ConfigureAuditFields();
    }
}
