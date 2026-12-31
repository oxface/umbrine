using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Technology;

namespace Umbrine.Personnel.Persistence;

internal sealed class TechnologyExperienceConfiguration
    : IEntityTypeConfiguration<TechnologyExperienceEntry>
{
    public void Configure(EntityTypeBuilder<TechnologyExperienceEntry> builder)
    {
        builder.ToTable("technology_experience");
        builder.HasKey(entry => new { entry.OrganizationId, entry.Id });
        builder.HasIndex(entry => new { entry.OrganizationId, entry.PersonId });
        builder
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(entry => new { entry.OrganizationId, entry.PersonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(entry => entry.Technologies);
        builder.PrimitiveCollection(entry => entry.TechnologyKeys);
        builder.Property(entry => entry.DeploymentContext).HasMaxLength(80);
        builder.Property(entry => entry.Provider).HasMaxLength(80);
        builder.Property(entry => entry.Activity).HasMaxLength(500);
        builder.Property(entry => entry.LastUsedOn);
        builder.Property(entry => entry.Version).IsConcurrencyToken();
        builder.Property(entry => entry.IsRemoved);
    }
}
