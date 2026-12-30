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
        builder.Property(x => x.ImportSourceKey).HasMaxLength(80).UseCollation("C");
        builder
            .HasIndex(x => new { x.OrganizationId, x.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_people_import_source_key");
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
        builder.PrimitiveCollection(x => x.ResponsibleHrUserIds).HasColumnType("uuid[]");
        builder
            .HasMany(x => x.RoleAssignments)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId });
        builder
            .Navigation(x => x.RoleAssignments)
            .HasField("roleAssignments")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
