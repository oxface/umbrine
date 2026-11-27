using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.AssignmentRequests;
using Umbrine.Projects.Assignments;

namespace Umbrine.Projects.Persistence;

internal sealed class ProjectAssignmentRequestConfiguration
    : IEntityTypeConfiguration<ProjectAssignmentRequest>
{
    public void Configure(EntityTypeBuilder<ProjectAssignmentRequest> builder)
    {
        builder.ToTable("assignment_requests");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.WorkDate);
        builder.Property(item => item.Description).HasMaxLength(500);
        builder.Property(item => item.DecisionNote).HasMaxLength(500);
        builder.Property(item => item.Status).HasConversion<int>().IsConcurrencyToken();
        builder.Property(item => item.ProjectId);
        builder.HasIndex(item => new
        {
            item.OrganizationId,
            item.PersonId,
            item.RequestedAt,
        });
        builder
            .HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(item => new { item.OrganizationId, item.AssignmentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.DecidedAt);
    }
}
