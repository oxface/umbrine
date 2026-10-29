using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Inference.Allowance;

internal sealed class InferenceLimitRow
{
    public string Scope { get; private set; } = "";
    public int MonthlyCalls { get; private set; }
    public long MonthlyTokens { get; private set; }
    public long Version { get; private set; } = 1;

    public static InferenceLimitRow Create(string scope) => new() { Scope = scope, Version = 0 };

    public void Revise(ChangeAllowance change)
    {
        if (
            change.MonthlyCalls is < 0 or > 1_000_000_000
            || change.MonthlyTokens is < 0 or > 1_000_000_000_000
            || change.ExpectedVersion < 0
            || string.IsNullOrWhiteSpace(change.Reason)
            || change.Reason.Length > 1000
        )
            throw new AllowancePolicyValidationException();
        if (Version != change.ExpectedVersion)
            throw new AllowancePolicyConflictException();

        MonthlyCalls = change.MonthlyCalls;
        MonthlyTokens = change.MonthlyTokens;
        Version++;
    }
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
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1L);
    }
}
