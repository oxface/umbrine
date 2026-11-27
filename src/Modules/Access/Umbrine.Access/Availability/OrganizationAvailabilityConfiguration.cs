using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Availability;

internal sealed class OrganizationAvailabilityConfiguration
    : IEntityTypeConfiguration<OrganizationAvailability>
{
    public void Configure(EntityTypeBuilder<OrganizationAvailability> builder)
    {
        builder.ToTable("organization_availability", "access");
        builder.HasKey(x => x.OrganizationId);
        builder.Property(x => x.OrganizationId).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<OrganizationRow>()
            .WithOne()
            .HasForeignKey<OrganizationAvailability>(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
