using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.ExpertRequests;

namespace Umbrine.Projects.Persistence;

internal sealed class ExpertInvitationConfiguration : IEntityTypeConfiguration<ExpertInvitation>
{
    public void Configure(EntityTypeBuilder<ExpertInvitation> builder)
    {
        builder.ToTable("expert_invitations");
        builder.HasKey(invite => new { invite.OrganizationId, invite.Id });
        builder.HasIndex(invite => new
        {
            invite.OrganizationId,
            invite.UserId,
            invite.Status,
        });
        builder
            .HasIndex(invite => new
            {
                invite.OrganizationId,
                invite.RequestId,
                invite.PersonId,
            })
            .IsUnique();
        builder.Property(invite => invite.DisplayName).IsRequired();
        builder.Property(invite => invite.RespondedAt);
        builder.Property(invite => invite.SentAt);
        // Supports counting the organization's invitations for the daily budget.
        builder.HasIndex(invite => new { invite.OrganizationId, invite.SentAt });
        builder
            .HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(invite => new { invite.OrganizationId, invite.AssignmentId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
