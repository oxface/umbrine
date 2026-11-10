using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Interviews.Reports;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewReportCompletionConfiguration
    : IEntityTypeConfiguration<InterviewReportCompletion>
{
    public void Configure(EntityTypeBuilder<InterviewReportCompletion> builder)
    {
        builder.ToTable("interview_report_completions");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.ReportId,
                x.Revision,
            })
            .IsUnique();
        builder.Property(x => x.OverallRating).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Summary).HasMaxLength(16000);
        builder.Property(x => x.ImpressionComment).HasMaxLength(8000);
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder.Property(x => x.OrganizationMethod).HasMaxLength(16000);
        builder.Property(x => x.PersonalMethod).HasMaxLength(16000);
        builder
            .HasOne<InterviewReport>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ReportId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.CompletionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(x => x.Findings)
            .HasField("findings")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Sources)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.CompletionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(x => x.Sources)
            .HasField("sources")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class CompletedReportFindingConfiguration
    : IEntityTypeConfiguration<CompletedReportFinding>
{
    public void Configure(EntityTypeBuilder<CompletedReportFinding> builder)
    {
        builder.ToTable("interview_report_completion_findings");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.CompletionId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
        builder.Property(x => x.Evidence).HasMaxLength(16000);
        builder.Property(x => x.Comment).HasMaxLength(16000);
        builder.Property(x => x.RequirementGap).HasMaxLength(8000);
        builder.Ignore(x => x.SourceKeys);
        builder.PrimitiveCollection<string[]>("sourceKeys").HasColumnName("SourceKeys");
    }
}

internal sealed class CompletedReportSourceConfiguration
    : IEntityTypeConfiguration<CompletedReportSource>
{
    public void Configure(EntityTypeBuilder<CompletedReportSource> builder)
    {
        builder.ToTable("interview_report_completion_sources");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.CompletionId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Label).HasMaxLength(256);
        builder.Property(x => x.Text).HasMaxLength(128000);
    }
}
