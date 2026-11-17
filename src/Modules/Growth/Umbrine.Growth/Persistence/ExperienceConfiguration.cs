using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Experience;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ExperienceConfiguration
    : IEntityTypeConfiguration<ExperienceRow>,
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
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.IsArchived,
        });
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
