using Isdlc.Domain.WorkItems;
using Isdlc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isdlc.Infrastructure.WorkItems;

public class ProjectTemplateConfiguration : IEntityTypeConfiguration<ProjectTemplate>
{
    public void Configure(EntityTypeBuilder<ProjectTemplate> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Content).HasMaxLength(ProjectTemplate.MaxContentLength);

        // Names are unique within a company.
        builder.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();

        builder.ConfigureAuditFields();
    }
}
