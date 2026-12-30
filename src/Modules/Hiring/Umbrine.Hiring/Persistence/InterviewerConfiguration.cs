using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewerExpertiseConfiguration
    : IEntityTypeConfiguration<InterviewerExpertise>
{
    public void Configure(EntityTypeBuilder<InterviewerExpertise> builder)
    {
        builder.ToTable("interviewers");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Notes).HasMaxLength(8000);
        builder.Property(x => x.PersonSlug).HasMaxLength(120);
        builder.HasIndex(x => new { x.OrganizationId, x.PersonSlug }).IsUnique();
        builder
            .HasMany(x => x.Qualifications)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Qualifications)
            .HasField("qualifications")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Ignore(x => x.Technologies);
        builder.PrimitiveCollection<string[]>("technologies").HasColumnName("Technologies");
    }
}

internal sealed class OpeningInterviewerPoolConfiguration
    : IEntityTypeConfiguration<OpeningInterviewerPool>
{
    public void Configure(EntityTypeBuilder<OpeningInterviewerPool> builder)
    {
        builder.ToTable("opening_interviewer_pools");
        builder.HasKey(x => new { x.OrganizationId, x.OpeningId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.PersonIds);
        builder.PrimitiveCollection<Guid[]>("personIds").HasColumnName("PersonIds");
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InterviewerQualificationEntryConfiguration
    : IEntityTypeConfiguration<InterviewerQualificationEntry>
{
    public void Configure(EntityTypeBuilder<InterviewerQualificationEntry> builder)
    {
        builder.ToTable("interviewer_qualifications");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.MaximumLevelKey).HasMaxLength(100);
        builder.Property(x => x.RubricFingerprint).HasMaxLength(64);
        builder.Property(x => x.TechnologyContext).HasMaxLength(8000);
    }
}
