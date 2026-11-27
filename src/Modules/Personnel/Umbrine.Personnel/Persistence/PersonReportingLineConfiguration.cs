using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonReportingLineConfiguration
    : IEntityTypeConfiguration<PersonReportingLine>
{
    public void Configure(EntityTypeBuilder<PersonReportingLine> builder)
    {
        builder.ToTable("reporting_lines");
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
            .HasDatabaseName("ux_reporting_lines_import_source_key");
        builder
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(item => new { item.OrganizationId, item.ManagerId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
