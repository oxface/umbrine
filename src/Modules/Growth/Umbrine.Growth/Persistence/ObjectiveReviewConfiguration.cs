using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Persistence;

internal sealed class ObjectiveReviewConfiguration : IEntityTypeConfiguration<ObjectiveReview>
{
    public void Configure(EntityTypeBuilder<ObjectiveReview> builder)
    {
        builder.ToTable("objective_reviews");
        builder.HasKey(x => new { x.OrganizationId, x.ObjectiveId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.AssignmentVersion).IsConcurrencyToken();
        builder.Property(x => x.ApproverName).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ApproverUserId,
            x.ApproverPersonId,
        });
        builder
            .HasOne<RoadmapObjective>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ObjectiveId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ObjectiveClaimDraftConfiguration
    : IEntityTypeConfiguration<ObjectiveClaimDraftRow>
{
    public void Configure(EntityTypeBuilder<ObjectiveClaimDraftRow> builder)
    {
        builder.ToTable("objective_claim_drafts");
        builder.HasKey(x => new { x.OrganizationId, x.ObjectiveId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder
            .HasOne<RoadmapObjective>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ObjectiveId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ObjectiveReviewRecordConfiguration
    : IEntityTypeConfiguration<ObjectiveReviewRecord>
{
    public void Configure(EntityTypeBuilder<ObjectiveReviewRecord> builder)
    {
        builder.ToTable("objective_review_records");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.Content).HasColumnType("jsonb");
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ObjectiveId,
            x.RecordedAt,
        });
        builder
            .HasOne<RoadmapObjective>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ObjectiveId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
