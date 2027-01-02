using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.AssignmentRequests;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.ExpertRequests;
using Umbrine.Projects.Teams;

namespace Umbrine.Projects.Persistence;

public sealed class ProjectsDbContext(
    DbContextOptions<ProjectsDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal const string Schema = "projects";
    internal Guid OrganizationId => Guid.Parse(OrganizationKey);
    private string OrganizationKey => tenants.Current.RequireTenant().Value;

    internal DbSet<CustomerAccountRecord> CustomerAccounts => Set<CustomerAccountRecord>();
    internal DbSet<ProjectDefinition> Projects => Set<ProjectDefinition>();
    internal DbSet<ReportingArticle> Articles => Set<ReportingArticle>();
    internal DbSet<ProjectAssignmentRequest> AssignmentRequests => Set<ProjectAssignmentRequest>();
    internal DbSet<Assignment> Assignments => Set<Assignment>();
    internal DbSet<ExpertRequest> ExpertRequests => Set<ExpertRequest>();
    internal DbSet<ExpertInvitation> ExpertInvitations => Set<ExpertInvitation>();
    internal DbSet<Team> Teams => Set<Team>();
    internal DbSet<ProjectTeamLink> ProjectTeams => Set<ProjectTeamLink>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasRlsSetting("umbrine.organization_id");

        modelBuilder.ApplyConfiguration(new CustomerAccountConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectConfiguration());
        modelBuilder.ApplyConfiguration(new ReportingArticleConfiguration());
        modelBuilder.ApplyConfiguration(new AssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectAssignmentRequestConfiguration());
        modelBuilder
            .Entity<ProjectAssignmentRequest>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder.ApplyConfiguration(new ExpertRequestConfiguration());
        modelBuilder.ApplyConfiguration(new ExpertInvitationConfiguration());
        modelBuilder.ApplyConfiguration(new ExpertInterestConfiguration());
        modelBuilder
            .Entity<ExpertInterest>()
            .HasTenantOwnership(
                response => response.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder.ApplyConfiguration(new TeamConfiguration());
        modelBuilder.ApplyConfiguration(new TeamMemberConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectTeamLinkConfiguration());
        modelBuilder
            .Entity<CustomerAccountRecord>()
            .HasTenantOwnership(
                account => account.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<ProjectDefinition>()
            .HasTenantOwnership(
                project => project.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<ReportingArticle>()
            .HasTenantOwnership(
                article => article.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<Assignment>()
            .HasTenantOwnership(
                assignment => assignment.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        modelBuilder
            .Entity<ExpertRequest>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<Team>()
            .HasTenantOwnership(
                team => team.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<ExpertInvitation>()
            .HasTenantOwnership(
                invite => invite.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<TeamMember>()
            .HasTenantOwnership(
                member => member.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<ProjectTeamLink>()
            .HasTenantOwnership(
                link => link.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        var history = modelBuilder.ConfigureAudit(Schema, "history");
        history.Property(x => x.Details).HasColumnType("jsonb");
        history.HasQueryFilter(x => x.TenantKey == OrganizationKey);
        history.HasRlsPolicy(nameof(AuditRecord.TenantKey));
    }
}
