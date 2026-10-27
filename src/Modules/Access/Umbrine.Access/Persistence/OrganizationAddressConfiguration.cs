using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationAddressConfiguration
    : IEntityTypeConfiguration<OrganizationAddressRow>
{
    public void Configure(EntityTypeBuilder<OrganizationAddressRow> builder)
    {
        builder.ToTable(
            "organization_addresses",
            table =>
                table.HasCheckConstraint(
                    "ck_organization_addresses_slug",
                    "\"Slug\" ~ '^[a-z0-9]+(-[a-z0-9]+)*$'"
                )
        );
        builder.HasKey(x => x.Slug).HasName("pk_organization_addresses");
        builder.Property(x => x.Slug).HasMaxLength(63).UseCollation("C");
        builder
            .HasOne<OrganizationRow>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
