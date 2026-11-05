using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;

namespace Umbrine.Hiring.Persistence;

internal sealed class CandidateBriefWarningConfiguration
    : IEntityTypeConfiguration<CandidateBriefWarningRow>
{
    public void Configure(EntityTypeBuilder<CandidateBriefWarningRow> builder)
    {
        builder.ToTable("candidate_brief_warnings");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.CriterionSlug,
            x.Position,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.Message).HasMaxLength(8000);
        builder.Ignore(x => x.SourceKeys);
        builder.PrimitiveCollection<string[]>("sourceKeys").HasColumnName("SourceKeys");
    }
}
