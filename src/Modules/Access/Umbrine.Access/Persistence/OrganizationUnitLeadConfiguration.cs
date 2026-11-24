using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Structure;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationUnitLeadConfiguration
    : IEntityTypeConfiguration<OrganizationUnitLead>
{
    public void Configure(EntityTypeBuilder<OrganizationUnitLead> builder)
    {
        builder.ToTable("organization_unit_leads");
        builder.HasKey(row => new { row.OrganizationId, row.Id });
        builder.Property(row => row.Id).ValueGeneratedNever();
        builder.Property(row => row.Title).HasMaxLength(100);
        builder
            .HasOne<OrganizationStructureDefinition>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.UnitId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
