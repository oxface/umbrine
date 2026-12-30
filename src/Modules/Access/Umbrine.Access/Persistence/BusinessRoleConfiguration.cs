using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class BusinessRoleConfiguration : IEntityTypeConfiguration<BusinessRoleRow>
{
    public void Configure(EntityTypeBuilder<BusinessRoleRow> builder)
    {
        builder.ToTable("business_roles");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Slug).HasMaxLength(110).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.NormalizedName).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.NormalizedName }).IsUnique();
        builder.PrimitiveCollection(x => x.Permissions).HasColumnType("text[]");
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<OrganizationRow>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BusinessRoleMembershipConfiguration
    : IEntityTypeConfiguration<BusinessRoleMembershipRow>
{
    public void Configure(EntityTypeBuilder<BusinessRoleMembershipRow> builder)
    {
        builder.ToTable("business_role_memberships");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.RoleId,
            x.UserId,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<BusinessRoleRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.RoleId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<MembershipRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.UserId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

// Organization-owned data identified by ID; editable role names never select business behavior.
internal sealed class BusinessRoleRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public required string[] Permissions { get; set; }
    public bool IsActive { get; set; } = true;
    public long Version { get; set; } = 1;
}

internal sealed class BusinessRoleMembershipRow
{
    public Guid OrganizationId { get; init; }
    public Guid RoleId { get; init; }
    public Guid UserId { get; init; }
    public bool IsAssigned { get; set; }
    public long Version { get; set; } = 1;
}
