using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Personnel.Persistence;

internal sealed class EmploymentPeriodRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid PersonId { get; init; }
    public Guid SourceId { get; init; }
    public DateOnly StartOn { get; init; }
    public DateOnly? EndOn { get; init; }
}

internal sealed class EmploymentPeriodConfiguration : IEntityTypeConfiguration<EmploymentPeriodRow>
{
    public void Configure(EntityTypeBuilder<EmploymentPeriodRow> builder)
    {
        builder.ToTable("employment_periods");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.HasIndex(x => new { x.OrganizationId, x.SourceId }).IsUnique();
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
