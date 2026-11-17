using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonRoleAssignmentConfiguration
    : IEntityTypeConfiguration<PersonRoleAssignmentRow>
{
    public void Configure(EntityTypeBuilder<PersonRoleAssignmentRow> b)
    {
        b.ToTable("role_assignments");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ProfileSlug).HasMaxLength(100);
        b.Property(x => x.ProfileName).HasMaxLength(200);
        b.Property(x => x.JobTitle).HasMaxLength(200);
        b.Property(x => x.CareerLevel).HasMaxLength(100);
        b.HasIndex(x => new
            {
                x.OrganizationId,
                x.PersonId,
                x.Position,
            })
            .IsUnique();
    }
}
