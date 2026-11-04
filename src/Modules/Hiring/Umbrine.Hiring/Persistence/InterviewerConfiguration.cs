using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Interviewers;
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
        builder.Ignore(x => x.Qualifications);
        builder.ComplexCollection<List<InterviewerQualification>, InterviewerQualification>(
            "qualifications",
            values =>
            {
                values.ToJson("Qualifications");
                values.Property(x => x.TechnologyContext).IsRequired(false);
            }
        );
        builder.Ignore(x => x.Technologies);
        builder.Property<string[]>("technologies").HasColumnName("Technologies");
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
        builder.Property<Guid[]>("personIds").HasColumnName("PersonIds");
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
