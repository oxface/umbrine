using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.AssessmentHistory;

namespace Umbrine.Growth.Persistence;

internal sealed class HistoricalBaselineConfiguration : IEntityTypeConfiguration<HistoricalBaseline>
{
    public void Configure(EntityTypeBuilder<HistoricalBaseline> builder)
    {
        builder.ToTable("historical_baselines");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.EvidenceJson).HasColumnType("jsonb");
        builder
            .HasOne<HistoricalAssessment>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.AssessmentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.ConfirmedAt,
        });
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.AssessmentId,
                x.SourceSkillKey,
                x.AssessmentVersion,
            })
            .IsUnique();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.AssessmentId,
                x.SourceSkillKey,
            })
            .HasFilter("\"ConfirmedAt\" IS NOT NULL")
            .IsUnique();
    }
}
