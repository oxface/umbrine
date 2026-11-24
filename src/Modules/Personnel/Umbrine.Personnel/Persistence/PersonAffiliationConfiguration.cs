using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Affiliations;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonAffiliationConfiguration : IEntityTypeConfiguration<PersonAffiliation>
{
    public void Configure(EntityTypeBuilder<PersonAffiliation> builder)
    {
        builder.ToTable("affiliations");
        builder.HasKey(item => new
        {
            item.OrganizationId,
            item.PersonId,
            item.Id,
        });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasIndex(item => new { item.OrganizationId, item.DefinitionId });
    }
}
