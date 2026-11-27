using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Operations;

internal sealed class SupportSessionConfiguration : IEntityTypeConfiguration<SupportSessionRecord>
{
    public void Configure(EntityTypeBuilder<SupportSessionRecord> builder)
    {
        builder.ToTable("support_sessions");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).ValueGeneratedNever();
        builder.Property(row => row.StaffIssuer).HasMaxLength(500);
        builder.Property(row => row.StaffSubject).HasMaxLength(250);
        builder.Property(row => row.OperatorName).HasMaxLength(250);
        builder.Property(row => row.PageSlug).HasMaxLength(63);
        builder.Property(row => row.Reason).HasMaxLength(500);
        builder.Property(row => row.Version).IsConcurrencyToken();
        builder.HasIndex(row => new { row.OrganizationId, row.RequestedAt });
        builder.HasOne<OrganizationRow>().WithMany().HasForeignKey(row => row.OrganizationId);
    }
}
