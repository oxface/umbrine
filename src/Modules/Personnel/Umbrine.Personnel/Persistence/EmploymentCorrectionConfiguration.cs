using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Personnel.Persistence;

internal sealed class EmploymentCorrectionConfiguration
    : IEntityTypeConfiguration<EmploymentCorrectionRow>
{
    public void Configure(EntityTypeBuilder<EmploymentCorrectionRow> builder)
    {
        builder.ToTable("employment_corrections");
        builder.HasKey(row => new { row.OrganizationId, row.Id });
        builder.Property(row => row.Reason).HasMaxLength(1000);
        builder.Property(row => row.EvidenceReference).HasMaxLength(500);
        builder.Property(row => row.Resolution).IsConcurrencyToken();
        builder
            .HasIndex(row => new
            {
                row.OrganizationId,
                row.PersonId,
                row.PeriodId,
            })
            .IsUnique()
            .HasFilter("\"Resolution\" IS NULL");
        builder
            .HasOne<EmploymentPeriodRow>()
            .WithMany()
            .HasPrincipalKey(period => new
            {
                period.OrganizationId,
                period.PersonId,
                period.Id,
            })
            .HasForeignKey(row => new
            {
                row.OrganizationId,
                row.PersonId,
                row.PeriodId,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
