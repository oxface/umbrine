using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Onboarding;

namespace Umbrine.Personnel.Persistence;

internal sealed class OnboardingActivityConfiguration
    : IEntityTypeConfiguration<OnboardingActivityRecord>
{
    public void Configure(EntityTypeBuilder<OnboardingActivityRecord> builder)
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
