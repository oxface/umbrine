using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Personnel.Persistence;

internal sealed class EmploymentPeriodConfiguration : IEntityTypeConfiguration<EmploymentPeriodRow>
{
    public void Configure(EntityTypeBuilder<EmploymentPeriodRow> builder)
    {
        builder.ToTable(
            "employment_periods",
            table =>
                table.HasCheckConstraint(
                    "ck_employment_period_source",
                    """("SourceId" IS NOT NULL) <> ("ExistingSource" IS NOT NULL)"""
                )
        );
        builder.Property(x => x.StartOn).IsConcurrencyToken();
        builder.Property(x => x.EndOn).IsConcurrencyToken();
        builder.Property(x => x.ExistingSource).IsConcurrencyToken();
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder
            .HasIndex(x => new { x.OrganizationId, x.SourceId })
            .IsUnique()
            .HasFilter("\"SourceId\" IS NOT NULL");
        builder
            .HasIndex(x => new { x.OrganizationId, x.PersonId })
            .IsUnique()
            .HasFilter("\"EndOn\" IS NULL");
        builder.HasAlternateKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.Id,
        });
        builder
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
