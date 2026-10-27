using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentityRow>
{
    public void Configure(EntityTypeBuilder<ExternalIdentityRow> builder)
    {
        builder.ToTable("external_identities");
        builder.HasKey(x => new { x.Issuer, x.Subject });
        builder.Property(x => x.Issuer).HasMaxLength(1024);
        builder.Property(x => x.Subject).HasMaxLength(255);
        builder
            .HasOne<AccountRow>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
