using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Umbrine.Handbook.Drafting;
using Umbrine.Handbook.Pages;

namespace Umbrine.Handbook.Persistence;

public sealed class HandbookDbContext(
    DbContextOptions<HandbookDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal const string Schema = "handbook";

    internal Guid RequiredOrganization => Guid.Parse(RequiredOrganizationKey);
    private string RequiredOrganizationKey => tenants.Current.RequireTenant().Value;

    internal DbSet<HandbookPage> Pages => Set<HandbookPage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasRlsSetting("umbrine.organization_id");
        modelBuilder.ApplyConfiguration(new HandbookPageConfiguration());
        modelBuilder.ApplyConfiguration(new HandbookDraftConversationConfiguration());
        modelBuilder
            .Entity<HandbookDraftConversationRow>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<HandbookPage>()
            .HasTenantOwnership(
                page => page.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            )
            .HasRls();

        var history = modelBuilder.ConfigureAudit(Schema, "history");
        history.Property(x => x.Details).HasColumnType("jsonb");
        history.HasQueryFilter(x => x.TenantKey == RequiredOrganizationKey);
        history.HasRlsPolicy(nameof(AuditRecord.TenantKey));
    }
}
