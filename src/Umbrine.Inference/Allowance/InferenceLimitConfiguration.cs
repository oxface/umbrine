using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Inference.Allowance;

internal sealed class InferenceLimitRow
{
    public string Scope { get; set; } = "";
    public int MonthlyCalls { get; set; }
    public long MonthlyTokens { get; set; }
}

internal sealed class InferenceLimitConfiguration : IEntityTypeConfiguration<InferenceLimitRow>
{
    public void Configure(EntityTypeBuilder<InferenceLimitRow> builder)
    {
        builder.ToTable(
            "limits",
            "inference",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_limits_nonnegative",
                    "\"MonthlyCalls\" >= 0 AND \"MonthlyTokens\" >= 0"
                );
            }
        );
        builder.HasKey(x => x.Scope);
        builder.Property(x => x.Scope).HasMaxLength(50);
    }
}
