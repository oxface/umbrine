using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class BusinessGrantConfiguration : IEntityTypeConfiguration<BusinessGrantRow>
{
    public void Configure(EntityTypeBuilder<BusinessGrantRow> builder)
    {
        builder.ToTable("business_grants");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.UserId,
            x.Permission,
        });
        builder.Property(x => x.Permission).HasMaxLength(120).UseCollation("C");
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<MembershipRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.UserId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BusinessGrantRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public required string Permission { get; init; }
    public bool IsGranted { get; set; }
    public long Version { get; set; } = 1;
}
