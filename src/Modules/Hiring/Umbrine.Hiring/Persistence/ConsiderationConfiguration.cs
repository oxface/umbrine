using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class ConsiderationConfiguration : IEntityTypeConfiguration<Consideration>
{
    public void Configure(EntityTypeBuilder<Consideration> builder)
    {
        builder.ToTable("considerations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.CandidateId,
                x.OpeningId,
            })
            .IsUnique();
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.ComplexProperty(
            x => x.ScreeningDecision,
            decision =>
            {
                decision.IsRequired(false);
                decision.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(50);
                decision.Property(x => x.Reason).HasMaxLength(8000);
                decision.Property(x => x.BasisVersion).HasMaxLength(64);
                decision.Property(x => x.BriefSourceVersion).HasMaxLength(64);
            }
        );
        builder.Property(x => x.CvText).HasMaxLength(250000);
        builder.Property(x => x.BackgroundNotes).HasMaxLength(128000);
        builder.Property(x => x.ScreeningNotes).HasMaxLength(128000);
        builder.Property(x => x.BriefSummary).HasMaxLength(32000);
        builder.Property(x => x.BriefSourceVersion).HasMaxLength(64);
        builder
            .HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CandidateId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Findings)
            .HasField("findings")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class CandidateBriefFindingConfiguration
    : IEntityTypeConfiguration<CandidateBriefFindingRow>
{
    public void Configure(EntityTypeBuilder<CandidateBriefFindingRow> builder)
    {
        builder.ToTable("candidate_brief_findings");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.Evidence).HasMaxLength(16000);
        builder.Property(x => x.ToVerify).HasMaxLength(16000);
        builder.Ignore(x => x.SourceKeys);
        builder.PrimitiveCollection<string[]>("sourceKeys").HasColumnName("SourceKeys");
        builder
            .HasMany(x => x.Warnings)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ConsiderationId,
                x.CriterionSlug,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Warnings)
            .HasField("warnings")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
