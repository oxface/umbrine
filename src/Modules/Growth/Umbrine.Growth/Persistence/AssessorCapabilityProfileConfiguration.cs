using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.AssessorCapabilities;

namespace Umbrine.Growth.Persistence;

internal sealed class AssessorCapabilityProfileConfiguration
    : IEntityTypeConfiguration<AssessorCapabilityProfile>
{
    public void Configure(EntityTypeBuilder<AssessorCapabilityProfile> builder)
    {
        builder.ToTable("assessor_capability_profiles");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.LinkedEvidence).HasColumnType("jsonb");
    }
}
