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
        builder.Property(item => item.ImportSourceKey).HasMaxLength(80).UseCollation("C");
        builder
            .HasIndex(item => new { item.OrganizationId, item.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_affiliations_import_source_key");
        builder.HasIndex(item => new { item.OrganizationId, item.DefinitionId });
    }
}
