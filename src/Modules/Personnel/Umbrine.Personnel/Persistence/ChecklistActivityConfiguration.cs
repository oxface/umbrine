using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Checklists;

namespace Umbrine.Personnel.Persistence;

internal sealed class ChecklistActivityConfiguration
    : IEntityTypeConfiguration<ChecklistActivityRecord>
{
    public void Configure(EntityTypeBuilder<ChecklistActivityRecord> builder)
    {
        builder.ToTable("onboarding_activities");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Title).HasMaxLength(160);
        builder
            .HasIndex(item => new
            {
                item.OrganizationId,
                item.AssigneeId,
                item.DueOn,
            })
            .HasFilter("\"CompletedAt\" IS NULL");
    }
}
