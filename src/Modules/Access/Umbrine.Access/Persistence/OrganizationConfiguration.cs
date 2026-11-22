using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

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
        builder.Property<int[]>("WorkingDayNumbers").HasDefaultValueSql("ARRAY[1, 2, 3, 4, 5]");
        builder.Property<DateOnly[]>("Holidays").HasDefaultValueSql("ARRAY[]::date[]");
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
