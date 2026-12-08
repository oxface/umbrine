using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class DailyWriteUsageConfiguration : IEntityTypeConfiguration<DailyWriteUsageRow>
{
    public void Configure(EntityTypeBuilder<DailyWriteUsageRow> builder)
    {
        builder.ToTable("daily_write_usage", table =>
            table.HasCheckConstraint("ck_daily_write_usage_count", "\"Count\" >= 1")
        );
        builder.HasKey(row => new
        {
            row.Kind,
            row.SubjectId,
            row.Day,
        });
    }
}
