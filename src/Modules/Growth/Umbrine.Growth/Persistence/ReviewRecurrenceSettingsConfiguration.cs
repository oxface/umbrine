using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ReviewRecurrenceSettingsConfiguration
    : IEntityTypeConfiguration<ReviewRecurrenceSettings>
{
    public void Configure(EntityTypeBuilder<ReviewRecurrenceSettings> builder)
    {
        builder.ToTable("review_recurrence_settings");
        builder.HasKey(x => x.OrganizationId);
        builder.Property(x => x.OrganizationId).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .Property(x => x.CareerLevelsJson)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb");
    }
}
