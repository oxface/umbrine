using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.ExpertRequests;

namespace Umbrine.Projects.Persistence;

internal sealed class ExpertInterestConfiguration : IEntityTypeConfiguration<ExpertInterest>
{
    internal const string UniquePersonIndex = "ux_expert_interest_request_person";

    public void Configure(EntityTypeBuilder<ExpertInterest> builder)
    {
        builder.ToTable("expert_interests");
        builder.HasKey(response => new { response.OrganizationId, response.Id });
        builder
            .HasIndex(response => new
            {
                response.OrganizationId,
                response.RequestId,
                response.PersonId,
            })
            .IsUnique()
            .HasDatabaseName(UniquePersonIndex);
        builder.Property(response => response.DisplayName).IsRequired();
        builder.Property(response => response.Note).HasMaxLength(1000);
        builder.Property(response => response.Status);
        builder.Property(response => response.UserId);
    }
}
