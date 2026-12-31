using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Experience;
using Umbrine.Growth.Framework;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ExperienceConfiguration
    : IEntityTypeConfiguration<ExperienceRow>,
        IEntityTypeConfiguration<ExperienceSkillRow>,
        IEntityTypeConfiguration<ExperienceEvidenceRow>,
        IEntityTypeConfiguration<ExperiencePolicyRow>,
        IEntityTypeConfiguration<ConfirmedExperienceRow>
{
    public void Configure(EntityTypeBuilder<ExperienceRow> b)
    {
        b.ToTable("experience_entries");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.Context).HasMaxLength(8000);
        b.Property(x => x.Frequency).HasMaxLength(4000);
        b.Property(x => x.Responsibilities).HasMaxLength(8000);
        b.HasMany(x => x.Skills).WithOne().HasForeignKey(x => new { x.OrganizationId, x.EntryId });
        b.HasMany(x => x.Evidence)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.EntryId });
        b.Navigation(x => x.Skills)
            .HasField("skills")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        b.Navigation(x => x.Evidence)
            .HasField("evidence")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        // Workspace totals and review sources read only complete, active entries of one person.
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.IsArchived,
            x.IsComplete,
        });
    }

    public void Configure(EntityTypeBuilder<ExperienceSkillRow> b)
    {
        b.ToTable("experience_skills");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.EntryId,
            x.Position,
        });
        b.Property(x => x.SkillSlug).HasMaxLength(100);
        b.Property(x => x.SkillName).HasMaxLength(200);
        b.Property(x => x.ActiveMonths).HasPrecision(12, 4);
        b.HasIndex(x => new
            {
                x.OrganizationId,
                x.EntryId,
                x.SkillSlug,
            })
            .IsUnique();
        b.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SkillId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ExperienceEvidenceRow> b)
    {
        b.ToTable("experience_evidence");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.EntryId,
            x.Position,
        });
        b.Property(x => x.Label).HasMaxLength(300);
        b.Property(x => x.Url).HasMaxLength(4000);
        b.Property(x => x.SuppliedText).HasMaxLength(16000);
    }

    public void Configure(EntityTypeBuilder<ExperiencePolicyRow> b)
    {
        b.ToTable("experience_policies");
        b.HasKey(x => new { x.OrganizationId, x.Revision });
        b.Property(x => x.Revision).ValueGeneratedNever();
        b.Property(x => x.ActiveMonthsPerXp).HasPrecision(12, 4);
        b.Property(x => x.Description).HasMaxLength(4000);
    }

    public void Configure(EntityTypeBuilder<ConfirmedExperienceRow> b)
    {
        b.ToTable("confirmed_experience");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.SkillSlug,
        });
        b.Property(x => x.SkillSlug).HasMaxLength(180);
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.SkillSlug,
            x.ConfirmedAt,
        });
    }
}
