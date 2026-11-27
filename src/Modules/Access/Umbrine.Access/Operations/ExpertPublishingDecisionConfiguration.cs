using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Operations;

internal sealed class ExpertPublishingDecisionConfiguration
    : IEntityTypeConfiguration<ExpertPublishingDecision>
{
    public void Configure(EntityTypeBuilder<ExpertPublishingDecision> builder)
    {
        builder.ToTable("expert_publishing_policy");
        builder.HasKey(row => row.OrganizationId);
        builder.Property(row => row.OrganizationId).ValueGeneratedNever();
        builder.Property(row => row.Version).IsConcurrencyToken();
        builder
            .HasOne<OrganizationRow>()
            .WithOne()
            .HasForeignKey<ExpertPublishingDecision>(row => row.OrganizationId);
    }
}
