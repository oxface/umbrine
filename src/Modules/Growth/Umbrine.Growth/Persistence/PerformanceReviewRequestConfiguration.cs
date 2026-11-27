using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class PerformanceReviewRequestConfiguration
    : IEntityTypeConfiguration<PerformanceReviewRequest>
{
    public void Configure(EntityTypeBuilder<PerformanceReviewRequest> builder)
    {
        builder.ToTable("performance_review_requests");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.EmployeeName).HasMaxLength(500);
        builder.Property(x => x.Note).HasMaxLength(PerformanceReviewRequest.NoteLimit);
        builder.Property(x => x.DecisionReason).HasMaxLength(PerformanceReviewRequest.NoteLimit);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder
            .HasOne(x => x.Review)
            .WithOne()
            .HasForeignKey<PerformanceReviewRequest>(x => new { x.OrganizationId, x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.RequestedAt,
        });
    }
}
