using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonReportingTimelineConfiguration
    : IEntityTypeConfiguration<PersonReportingTimeline>
{
    public void Configure(EntityTypeBuilder<PersonReportingTimeline> builder)
    {
        builder.ToTable("reporting_timelines");
        builder.HasKey(item => new { item.OrganizationId, item.PersonId });
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder
            .HasOne<PersonRow>()
            .WithOne()
            .HasForeignKey<PersonReportingTimeline>(item => new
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
