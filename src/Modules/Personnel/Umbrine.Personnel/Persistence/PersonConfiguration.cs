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
        builder.Property(x => x.DraftName).HasMaxLength(200);
        builder.Property(x => x.RecordedName).HasMaxLength(200);
        builder.Property(x => x.DraftEmail).HasMaxLength(254);
        builder.Property(x => x.RecordedEmail).HasMaxLength(254);
        builder
            .HasIndex(x => new { x.OrganizationId, x.LinkedUserId })
            .IsUnique()
            .HasDatabaseName("ux_people_linked_account");
        builder.Property(x => x.ResponsibleHrUserIds).HasColumnType("uuid[]");
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
