using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class InvitationConfiguration : IEntityTypeConfiguration<InvitationRow>
{
    public void Configure(EntityTypeBuilder<InvitationRow> builder)
    {
        builder.ToTable("invitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.NormalizedEmail).HasMaxLength(254).UseCollation("C");
        builder.Property(x => x.TokenHash).HasMaxLength(64).UseCollation("C");
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder
            .HasIndex(x => new { x.OrganizationId, x.NormalizedEmail })
            .IsUnique()
            .HasFilter("\"AcceptedBy\" IS NULL AND NOT \"IsRevoked\"");
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<OrganizationRow>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AccountRow>()
            .WithMany()
            .HasForeignKey(x => x.AcceptedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
