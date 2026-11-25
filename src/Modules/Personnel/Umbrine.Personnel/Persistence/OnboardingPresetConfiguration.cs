using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Onboarding;

namespace Umbrine.Personnel.Persistence;

internal sealed class OnboardingPresetConfiguration
    : IEntityTypeConfiguration<OnboardingPresetRecord>
{
    public void Configure(EntityTypeBuilder<OnboardingPresetRecord> builder)
    {
        builder.ToTable("onboarding_presets");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder.Property(item => item.Name).HasMaxLength(120);
        builder.Property(item => item.Activities).HasColumnType("jsonb");
    }
}
