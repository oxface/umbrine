using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Messaging.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Structure;

namespace Umbrine.Access.Persistence;

// The pre-admission global registry. Every organization query is explicitly scoped by the operation.
public sealed class AccessDbContext(DbContextOptions<AccessDbContext> options) : DbContext(options)
{
    internal DbSet<BusinessGrantRow> BusinessGrants => Set<BusinessGrantRow>();
    internal DbSet<BusinessRoleRow> BusinessRoles => Set<BusinessRoleRow>();
    internal DbSet<BusinessRoleMembershipRow> BusinessRoleMemberships =>
        Set<BusinessRoleMembershipRow>();
    internal DbSet<AccountRow> Accounts => Set<AccountRow>();
    internal DbSet<ExternalIdentityRow> Identities => Set<ExternalIdentityRow>();
    internal DbSet<OrganizationStructure> OrganizationStructures => Set<OrganizationStructure>();
    internal DbSet<OrganizationRow> Organizations => Set<OrganizationRow>();
    internal DbSet<OrganizationAddressRow> OrganizationAddresses => Set<OrganizationAddressRow>();
    internal DbSet<InvitationRow> Invitations => Set<InvitationRow>();
    internal DbSet<MembershipRow> Memberships => Set<MembershipRow>();
    internal DbSet<CustomerSessionRow> CustomerSessions => Set<CustomerSessionRow>();

    /// <summary>
    /// Translates to the worker's invitation-scoped readmission check; only valid in EF queries.
    /// </summary>
    internal static bool InvitationSupersededByReadmission(
        Guid organizationId,
        Guid invitationId
    ) => throw new NotSupportedException();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateAuditChanges();
        this.ValidateOutboxChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateAuditChanges();
        this.ValidateOutboxChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("access");
        modelBuilder
            .HasDbFunction(() => InvitationSupersededByReadmission(default, default))
            .HasName("invitation_superseded_by_readmission")
            .HasSchema("access")
            .IsNullable(false);
        modelBuilder.ConfigurePostgresOutbox("access", "outbox_messages");
        modelBuilder
            .ConfigureAudit("access", "history")
            .Property(x => x.Details)
            .HasColumnType("jsonb");
        modelBuilder.ApplyConfiguration(new BusinessGrantConfiguration());
        modelBuilder.ApplyConfiguration(new BusinessRoleConfiguration());
        modelBuilder.ApplyConfiguration(new BusinessRoleMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new ExternalIdentityConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationStructureConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationStructureDefinitionConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationUnitLeadConfiguration());
        modelBuilder.ApplyConfiguration(new MembershipConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationAddressConfiguration());
        modelBuilder.ApplyConfiguration(new InvitationConfiguration());
        modelBuilder.ApplyConfiguration(new WorkflowNoticeReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new WorkflowEmailPreferenceConfiguration());
        modelBuilder.ApplyConfiguration(new DailyWriteUsageConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerSessionConfiguration());
    }
}

internal sealed class AccountRow
{
    public Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? VerifiedNotificationEmail { get; set; }

    // Set when a verified address first appears; workflow activity before it is not emailed.
    public DateTimeOffset? NotificationEmailSince { get; set; }
}

internal sealed class ExternalIdentityRow
{
    public required string Issuer { get; init; }
    public required string Subject { get; init; }
    public Guid UserId { get; init; }
}

internal sealed class OrganizationAddressRow
{
    public required string Slug { get; init; }
    public Guid OrganizationId { get; init; }
}

internal sealed class InvitationRow
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public required string Email { get; init; }
    public required string NormalizedEmail { get; init; }
    public required string TokenHash { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public Guid? AcceptedBy { get; set; }
    public bool IsRevoked { get; set; }
    public long Version { get; set; } = 1;
}
