using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Persistence;
using Umbrine.Handbook.Persistence;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Persistence;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

/// <summary>Inventories module persistence models for organization isolation.</summary>
/// <remarks>
/// Access contexts are deliberately excluded. They own the tenant registry itself (organizations,
/// memberships, invitations, grants and availability) and serve tenantless account and admission
/// flows, so Access operations scope organization rows explicitly instead of through ownership filters.
/// </remarks>
[Collection("Foundation")]
public sealed class PersistenceTenancyTests(FoundationFixture fixture)
{
    // Business rows use OrganizationId; Gloaming audit records use TenantKey and agent,
    // checkpoint and transcript rows use PartitionKey.
    private static readonly string[] TenantKeys = ["OrganizationId", "TenantKey", "PartitionKey"];

    [Theory]
    [InlineData(typeof(PersonnelDbContext))]
    [InlineData(typeof(GrowthDbContext))]
    [InlineData(typeof(HiringDbContext))]
    [InlineData(typeof(TimeReportingDbContext))]
    [InlineData(typeof(ProjectsDbContext))]
    [InlineData(typeof(HandbookDbContext))]
    public async Task ModuleDbContexts_TenantKeyedEntities_HaveOwnershipOrQueryFilter(
        Type contextType
    )
    {
        await using var services = fixture.Services(
            Guid.Empty,
            null,
            configureServices: collection =>
                collection.AddTimeReportingModule(fixture.ConnectionString)
        );
        await using var scope = services.CreateAsyncScope();
        var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);

        var unscoped = db
            .Model.GetEntityTypes()
            .Where(type =>
                !type.IsOwned() && TenantKeys.Any(key => type.FindProperty(key) is not null)
            )
            .Where(type =>
                type.FindTenantOwnershipProperty() is null
                && type.GetRootType().GetDeclaredQueryFilters().Count == 0
            )
            .Select(type => type.Name)
            .Order()
            .ToArray();

        Assert.Empty(unscoped);
    }
}
