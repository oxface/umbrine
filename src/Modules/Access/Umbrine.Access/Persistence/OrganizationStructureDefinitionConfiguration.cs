using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Structure;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationStructureDefinitionConfiguration
    : IEntityTypeConfiguration<OrganizationStructureDefinition>
{
    public void Configure(EntityTypeBuilder<OrganizationStructureDefinition> builder)
    {
        builder.ToTable("organization_structure_definitions");
        builder.HasKey(row => new { row.OrganizationId, row.Id });
        builder.Property(row => row.Id).ValueGeneratedNever();
        builder.Property(row => row.Name).HasMaxLength(120);
        builder.Property(row => row.ImportSourceKey).HasMaxLength(80).UseCollation("C");
        builder
            .HasIndex(row => new { row.OrganizationId, row.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_structure_definitions_import_source_key");
        builder
            .HasOne<OrganizationStructureDefinition>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.ParentId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
