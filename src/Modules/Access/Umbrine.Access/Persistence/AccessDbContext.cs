using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Umbrine.Access.Persistence;

// The pre-admission global registry. Every organization query is explicitly scoped by the operation.
public sealed class AccessDbContext(DbContextOptions<AccessDbContext> options) : DbContext(options)
{
    internal DbSet<AccountRow> Accounts => Set<AccountRow>();
    internal DbSet<ExternalIdentityRow> Identities => Set<ExternalIdentityRow>();
    internal DbSet<OrganizationRow> Organizations => Set<OrganizationRow>();
    internal DbSet<OrganizationAddressRow> OrganizationAddresses => Set<OrganizationAddressRow>();
    internal DbSet<MembershipRow> Memberships => Set<MembershipRow>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateAuditChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateAuditChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("access");
        modelBuilder
            .ConfigureAudit("access", "history")
            .Property(x => x.Details)
            .HasColumnType("jsonb");
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new ExternalIdentityConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder.ApplyConfiguration(new MembershipConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationAddressConfiguration());
    }
}

internal sealed class AccountRow
{
    public Guid Id { get; init; }
    public required string DisplayName { get; init; }
}

internal sealed class ExternalIdentityRow
{
    public required string Issuer { get; init; }
    public required string Subject { get; init; }
    public Guid UserId { get; init; }
}

internal sealed class OrganizationRow
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public long Version { get; set; } = 1;
}

internal sealed class MembershipRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public bool IsActive { get; set; } = true;
    public bool CanAdminister { get; set; }
    public bool CanManageBusinessGrants { get; set; }
    public long Version { get; set; } = 1;
}

internal sealed class OrganizationAddressRow
{
    public required string Slug { get; init; }
    public Guid OrganizationId { get; init; }
}
