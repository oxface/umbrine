using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Structure;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationStructureConfiguration
    : IEntityTypeConfiguration<OrganizationStructure>
{
    public void Configure(EntityTypeBuilder<OrganizationStructure> builder)
    {
        builder.ToTable("organization_structures");
        builder.HasKey(row => row.OrganizationId);
        builder.Property(row => row.OrganizationId).ValueGeneratedNever();
        builder.Property(row => row.Version).IsConcurrencyToken();
        builder
            .HasOne<OrganizationRow>()
            .WithOne()
            .HasForeignKey<OrganizationStructure>(row => row.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(row => row.Definitions)
            .WithOne()
            .HasForeignKey(row => row.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(row => row.Definitions)
            .HasField("definitions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasMany(row => row.UnitLeads)
            .WithOne()
            .HasForeignKey(row => row.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(row => row.UnitLeads)
            .HasField("unitLeads")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
