using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningConfiguration : IEntityTypeConfiguration<Opening>
{
    public void Configure(EntityTypeBuilder<Opening> builder)
    {
        builder.ToTable("openings");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.ComplexProperty(
            x => x.Draft,
            draft =>
            {
                draft.ToJson("DraftJson");
                draft.ComplexProperty(x => x.OpeningType).IsRequired(false);
                draft.ComplexCollection(x => x.AdditionalCriteria);
                draft.ComplexCollection(
                    x => x.Requirements,
                    requirement => requirement.Property(x => x.Priority).HasConversion<string>()
                );
            }
        );
    }
}
