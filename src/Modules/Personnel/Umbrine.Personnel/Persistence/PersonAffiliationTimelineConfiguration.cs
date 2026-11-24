using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Affiliations;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonAffiliationTimelineConfiguration
    : IEntityTypeConfiguration<PersonAffiliationTimeline>
{
    public void Configure(EntityTypeBuilder<PersonAffiliationTimeline> builder)
    {
        builder.ToTable("affiliation_timelines");
        builder.HasKey(item => new { item.OrganizationId, item.PersonId });
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder
            .HasOne<PersonRow>()
            .WithOne()
            .HasForeignKey<PersonAffiliationTimeline>(item => new
            {
                item.OrganizationId,
                item.PersonId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(item => item.Periods)
            .WithOne()
            .HasForeignKey(item => new { item.OrganizationId, item.PersonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(item => item.Periods)
            .HasField("periods")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
