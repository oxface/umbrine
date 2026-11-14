using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Persistence;

internal sealed class RoadmapAssessorSetConfiguration
    : IEntityTypeConfiguration<RoadmapAssessorSetRow>
{
    public void Configure(EntityTypeBuilder<RoadmapAssessorSetRow> builder)
    {
        builder.ToTable("roadmap_assessor_sets");
        builder.HasKey(x => new { x.OrganizationId, x.RoadmapId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<Roadmap>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.RoadmapId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Assessors)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.RoadmapId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Assessors).AutoInclude();
    }
}

internal sealed class RoadmapAssessorConfiguration : IEntityTypeConfiguration<RoadmapAssessorRow>
{
    public void Configure(EntityTypeBuilder<RoadmapAssessorRow> builder)
    {
        builder.ToTable("roadmap_assessors");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.RoadmapId,
            x.UserId,
        });
        builder.Property(x => x.DisplayName).HasMaxLength(500);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.UserId,
            x.PersonId,
        });
    }
}
