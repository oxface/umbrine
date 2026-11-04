using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentExclusionConfiguration
    : IEntityTypeConfiguration<InterviewContentExclusionRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentExclusionRow> builder)
    {
        builder.ToTable("interview_content_exclusions");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.CreatedAt,
        });
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.ItemId,
        });
        builder.Property(x => x.Reason).HasMaxLength(8000);
        builder.ComplexProperty(
            x => x.Content,
            proposal =>
            {
                proposal.ToJson("ContentJson");
                InterviewContentJson.ConfigureProposal(proposal);
            }
        );
    }
}
