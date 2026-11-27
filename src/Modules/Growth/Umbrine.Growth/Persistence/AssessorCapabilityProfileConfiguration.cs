using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.AssessorCapabilities;
using Umbrine.Growth.Framework;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class AssessorCapabilityProfileConfiguration
    : IEntityTypeConfiguration<AssessorCapabilityProfile>,
        IEntityTypeConfiguration<AssessorCapabilitySkill>,
        IEntityTypeConfiguration<AssessorCapabilityTag>,
        IEntityTypeConfiguration<AssessorCapabilityEvidence>
{
    public void Configure(EntityTypeBuilder<AssessorCapabilityProfile> builder)
    {
        builder.ToTable("assessor_capability_profiles");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasMany(x => x.Skills)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId });
        builder
            .HasMany(x => x.TaggedAreas)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId });
        builder
            .HasMany(x => x.Evidence)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId });
        builder
            .Navigation(x => x.Skills)
            .HasField("skills")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .Navigation(x => x.TaggedAreas)
            .HasField("taggedAreas")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .Navigation(x => x.Evidence)
            .HasField("evidence")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }

    public void Configure(EntityTypeBuilder<AssessorCapabilitySkill> builder)
    {
        builder.ToTable("assessor_capability_skills");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.SkillId,
        });
        builder
            .HasOne<Skill>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SkillId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<AssessorCapabilityTag> builder)
    {
        builder.ToTable("assessor_capability_tags");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.TagId,
        });
        builder
            .HasOne<SkillTagRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.TagId })
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<AssessorCapabilityEvidence> builder)
    {
        builder.ToTable("assessor_capability_evidence");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.Kind,
            x.SourceId,
            x.SkillSlug,
        });
        builder.Property(x => x.SkillSlug).HasMaxLength(100);
        builder.Property(x => x.SkillName).HasMaxLength(200);
        builder
            .HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
