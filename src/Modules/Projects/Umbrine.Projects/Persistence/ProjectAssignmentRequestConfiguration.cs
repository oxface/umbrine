using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.AssignmentRequests;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Persistence;

internal sealed class ProjectAssignmentRequestConfiguration
    : IEntityTypeConfiguration<ProjectAssignmentRequest>
{
    internal const string PendingPersonDateIndex = "ux_assignment_requests_pending_person_date";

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

        // A person has at most one pending request per work date. Decided requests remain
        // history, so a withdrawn or declined date can be requested again.
        builder
            .HasIndex(item => new
            {
                item.OrganizationId,
                item.PersonId,
                item.WorkDate,
            })
            .IsUnique()
            .HasFilter($"\"Status\" = {(int)AssignmentRequestStatus.Pending}")
            .HasDatabaseName(PendingPersonDateIndex);
        builder.HasIndex(item => new
        {
            item.OrganizationId,
            item.Status,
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
