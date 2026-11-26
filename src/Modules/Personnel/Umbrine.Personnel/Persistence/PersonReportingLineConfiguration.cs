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
        builder
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(item => new { item.OrganizationId, item.ManagerId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
