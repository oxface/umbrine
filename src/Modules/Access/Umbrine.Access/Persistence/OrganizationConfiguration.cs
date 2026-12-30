using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Contracts;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<OrganizationRow>
{
    public void Configure(EntityTypeBuilder<OrganizationRow> builder)
    {
        builder.ToTable("organizations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Slug).HasMaxLength(63).UseCollation("C");
        builder.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("ux_organizations_slug");
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).HasDefaultValue("UTC");
        builder
            .PrimitiveCollection<int[]>("WorkingDayNumbers")
            .HasDefaultValueSql("ARRAY[1, 2, 3, 4, 5]");
        ConfigureHolidays(builder.Property<CalendarHoliday[]>("Holidays"));
        ConfigureHolidays(builder.Property<CalendarHoliday[]>("LocationHolidays"));
        builder.Property(x => x.IsDemo).HasDefaultValue(false);
        builder.Property(x => x.ExpertPublishingEnabled).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken();
    }

    private static void ConfigureHolidays(PropertyBuilder<CalendarHoliday[]> property)
    {
        property
            .HasConversion(
                holidays => JsonSerializer.Serialize(holidays, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<CalendarHoliday[]>(
                        json,
                        (JsonSerializerOptions?)null
                    )!,
                new ValueComparer<CalendarHoliday[]>(
                    (first, second) => first!.SequenceEqual(second!),
                    holidays =>
                        holidays.Aggregate(0, (hash, holiday) => HashCode.Combine(hash, holiday)),
                    holidays => holidays.ToArray()
                )
            )
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb");
    }
}
