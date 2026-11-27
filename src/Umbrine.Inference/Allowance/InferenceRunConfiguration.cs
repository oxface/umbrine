using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Inference.Allowance;

internal sealed class InferenceRunConfiguration : IEntityTypeConfiguration<InferenceRun>
{
    public void Configure(EntityTypeBuilder<InferenceRun> builder)
    {
        builder.ToTable("runs", "inference");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).ValueGeneratedNever();
        builder.HasIndex(row => new
        {
            row.OrganizationId,
            row.StartedAt,
            row.Id,
        });
    }
}
