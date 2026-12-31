using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

/// <summary>A server-side customer application session. Tenantless, like the Access registry.</summary>
internal sealed class CustomerSessionRow
{
    public required string KeyHash { get; init; }

    // Null when the signed-in identity had no registered account yet.
    public Guid? UserId { get; init; }
    public required byte[] Payload { get; set; }
    public DateTimeOffset IssuedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; set; }
}

internal sealed class CustomerSessionConfiguration : IEntityTypeConfiguration<CustomerSessionRow>
{
    public void Configure(EntityTypeBuilder<CustomerSessionRow> builder)
    {
        builder.ToTable("customer_sessions");
        builder.HasKey(row => row.KeyHash);
        builder.Property(row => row.KeyHash).HasMaxLength(64).UseCollation("C");
        builder.HasIndex(row => row.ExpiresAt);
        builder
            .HasOne<AccountRow>()
            .WithMany()
            .HasForeignKey(row => row.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
