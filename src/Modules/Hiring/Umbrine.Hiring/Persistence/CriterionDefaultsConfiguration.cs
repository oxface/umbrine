using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

internal sealed class CriterionDefaultsConfiguration
    : IEntityTypeConfiguration<CriterionDefaultsRow>
{
    public void Configure(EntityTypeBuilder<CriterionDefaultsRow> builder)
    {
        builder.ToTable("criterion_defaults");
        builder.HasKey(x => x.OrganizationId);
        builder.ComplexCollection(x => x.Levels, levels => levels.ToJson("LevelsJson"));
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
