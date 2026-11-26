using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Checklists;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class ChecklistPresetConfiguration : IEntityTypeConfiguration<ChecklistPresetRecord>
{
    public void Configure(EntityTypeBuilder<ChecklistPresetRecord> builder)
    {
        builder.ToTable("onboarding_presets");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder.Property(item => item.Purpose).HasDefaultValue(ChecklistPurpose.Onboarding);
        builder.Property(item => item.Name).HasMaxLength(120);
        builder
            .HasMany(item => item.Activities)
            .WithOne()
            .HasForeignKey(item => new { item.OrganizationId, item.PresetId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Activities).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
