using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Catalogue;

namespace Umbrine.Projects.Persistence;

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable(
            "assignments",
            table =>
                table.HasCheckConstraint(
                    "ck_assignments_dates",
                    "\"EndsOn\" IS NULL OR \"EndsOn\" >= \"StartsOn\""
                )
        );
        builder.HasKey(assignment => new { assignment.OrganizationId, assignment.Id });
        builder
            .Property(assignment => assignment.ImportSourceKey)
            .HasMaxLength(80)
            .UseCollation("C");
        builder
            .HasIndex(assignment => new { assignment.OrganizationId, assignment.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_assignments_import_source_key");
        builder.Property(assignment => assignment.Responsibility).HasMaxLength(200);
        // The initial migration owns the date lookup index across the scalar and complex fields.
        builder.ComplexProperty(
            assignment => assignment.Period,
            period =>
            {
                period.Property(value => value.StartsOn).HasColumnName("StartsOn");
                period.Property(value => value.EndsOn).HasColumnName("EndsOn").IsConcurrencyToken();
            }
        );
        builder
            .HasOne<ProjectDefinition>()
            .WithMany()
            .HasForeignKey(assignment => new { assignment.OrganizationId, assignment.ProjectId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
