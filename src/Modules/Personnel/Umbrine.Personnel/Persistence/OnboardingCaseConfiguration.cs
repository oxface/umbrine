using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Onboarding;

namespace Umbrine.Personnel.Persistence;

internal sealed class OnboardingCaseConfiguration : IEntityTypeConfiguration<OnboardingCaseRecord>
{
    public void Configure(EntityTypeBuilder<OnboardingCaseRecord> builder)
    {
        builder.ToTable("onboarding_cases");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder.Property(item => item.PresetName).HasMaxLength(120);
        builder.HasIndex(item => new { item.OrganizationId, item.EmploymentPeriodId }).IsUnique();
        builder.HasIndex(item => new
        {
            item.OrganizationId,
            item.PersonId,
            item.State,
        });
        builder
            .HasOne<EmploymentPeriodRow>()
            .WithMany()
            .HasForeignKey(item => new
            {
                item.OrganizationId,
                item.PersonId,
                item.EmploymentPeriodId,
            })
            .HasPrincipalKey(item => new
            {
                item.OrganizationId,
                item.PersonId,
                item.Id,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(item => item.Activities)
            .WithOne()
            .HasForeignKey(item => new { item.OrganizationId, item.CaseId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(item => item.Activities)
            .HasField("activities")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
