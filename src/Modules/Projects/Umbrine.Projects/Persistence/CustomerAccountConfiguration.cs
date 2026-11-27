using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Catalogue;

namespace Umbrine.Projects.Persistence;

internal sealed class CustomerAccountConfiguration : IEntityTypeConfiguration<CustomerAccountRecord>
{
    public void Configure(EntityTypeBuilder<CustomerAccountRecord> builder)
    {
        builder.ToTable("customer_accounts");
        builder.HasKey(account => new { account.OrganizationId, account.Id });
        builder.Property(account => account.ImportSourceKey).HasMaxLength(80).UseCollation("C");
        builder
            .HasIndex(account => new { account.OrganizationId, account.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_customer_accounts_import_source_key");
        builder.Property(account => account.Name).HasMaxLength(200);
        builder.Property(account => account.ClosedAt).IsConcurrencyToken();
        builder.Property(account => account.OwnershipVersion).IsConcurrencyToken();
        builder.HasIndex(account => new { account.OrganizationId, account.OwningDepartmentId });
    }
}
