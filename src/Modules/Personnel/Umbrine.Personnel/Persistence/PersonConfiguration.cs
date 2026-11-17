using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<PersonRow>
{
    public void Configure(EntityTypeBuilder<PersonRow> builder)
    {
        builder.ToTable("people");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(110).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.ComplexProperty(
            x => x.DraftProfile,
            profile =>
            {
                profile.Property(x => x.DisplayName).HasColumnName("DraftName").HasMaxLength(200);
                profile.Property(x => x.ContactEmail).HasColumnName("DraftEmail").HasMaxLength(254);
            }
        );
        builder.ComplexProperty(
            x => x.RecordedProfile,
            profile =>
            {
                profile.IsRequired(false);
                profile
                    .Property(x => x.DisplayName)
                    .HasColumnName("RecordedName")
                    .HasMaxLength(200);
                profile
                    .Property(x => x.ContactEmail)
                    .HasColumnName("RecordedEmail")
                    .HasMaxLength(254);
            }
        );
        builder
            .HasIndex(x => new { x.OrganizationId, x.LinkedUserId })
            .IsUnique()
            .HasDatabaseName("ux_people_linked_account");
        builder.Property(x => x.ResponsibleHrUserIds).HasColumnType("uuid[]");
        builder.Property(x => x.RoleAssignments).HasColumnType("jsonb");
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
