using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.ExpertRequests;

namespace Umbrine.Projects.Persistence;

internal sealed class ExpertRequestConfiguration : IEntityTypeConfiguration<ExpertRequest>
{
    public void Configure(EntityTypeBuilder<ExpertRequest> builder)
    {
        builder.ToTable(
            "expert_requests",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_expert_request_dates",
                    "\"EndsOn\" IS NOT NULL AND \"EndsOn\" >= \"StartsOn\""
                );
                table.HasCheckConstraint(
                    "ck_expert_request_effort",
                    """
                    ("ExpectedEffortHours" IS NULL AND "ExpectedEffortCadence" IS NULL)
                    OR ("ExpectedEffortHours" IS NOT NULL AND "ExpectedEffortHours" > 0
                        AND "ExpectedEffortCadence" IS NOT NULL AND "ExpectedEffortCadence" IN (1, 2))
                    """
                );
            }
        );
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.HasIndex(item => new
        {
            item.OrganizationId,
            item.RequesterUserId,
            item.Id,
        });
        builder.Property(item => item.RequesterName).IsRequired();
        builder.Property(item => item.Title).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(2000).IsRequired();
        builder.Property(item => item.IsCancelled);
        builder.Property(item => item.InterestDeadline);
        builder.Property(item => item.OpportunityClosed);
        builder.Property(item => item.OpportunityAudiencePersonIds);
        builder
            .HasMany(item => item.Responses)
            .WithOne()
            .HasForeignKey(response => new { response.OrganizationId, response.RequestId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Responses).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Property(item => item.ExpectedEffortHours);
        builder.Property(item => item.ExpectedEffortCadence);
        builder.Property(item => item.Technologies);
        builder.Property(item => item.DeploymentContext).HasMaxLength(80);
        builder.Property(item => item.PreferredProvider).HasMaxLength(80);
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder.ComplexProperty(
            item => item.Window,
            period =>
            {
                period.Property(value => value.StartsOn).HasColumnName("StartsOn");
                period.Property(value => value.EndsOn).HasColumnName("EndsOn");
            }
        );
        builder
            .HasMany(item => item.Invitations)
            .WithOne()
            .HasForeignKey(invite => new { invite.OrganizationId, invite.RequestId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(item => item.Invitations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
