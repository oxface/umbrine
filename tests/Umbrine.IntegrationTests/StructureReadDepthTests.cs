using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class StructureReadDepthTests(FoundationFixture fixture)
{
    [Fact]
    public async Task UnitLeads_SchedulingOnePerson_ReadsOnlyTheirEligibility()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        var clock = new FixedClock(new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero));
        await using var global = fixture.Services(owner.Id, null, clock: clock);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Narrow lead reads", cancellationToken);
        await using var setup = fixture.Services(owner.Id, organization.Id, clock: clock);
        await GrantAsync(setup, owner.Id, PersonnelPermissions.Manage, cancellationToken);
        await GrantAsync(setup, owner.Id, PersonnelPermissions.LinkAccounts, cancellationToken);
        await GrantAsync(
            setup,
            owner.Id,
            OrganizationStructurePermissions.Manage,
            cancellationToken
        );
        await GrantAsync(
            setup,
            owner.Id,
            OrganizationStructurePermissions.AssignUnitLeads,
            cancellationToken
        );
        const string email = "lead-read-depth@example.test";
        var invitation = await setup
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, cancellationToken);
        await using var recipient = fixture.Services(employee.Id, null, email, clock: clock);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, cancellationToken);

        var people = setup.GetRequiredService<IPeople>();
        var unlinked = await RecordPersonAsync(people, "Alex", cancellationToken);
        var linked = await RecordPersonAsync(people, "Riley", cancellationToken);
        await people.LinkAccountAsync(
            linked.Slug,
            new(employee.Id, linked.Version),
            cancellationToken
        );
        var draft = await people.CreateAsync(new("Draft", null), cancellationToken);
        var workspace = await CreateUnitAsync(setup, cancellationToken);
        var unit = Assert.Single(workspace.Definitions);

        var reads = new ReadRecorder();
        await using var measured = fixture.Services(
            owner.Id,
            organization.Id,
            clock: clock,
            configureServices: services =>
            {
                services.ConfigureDbContext<AccessDbContext>(
                    options => options.AddInterceptors(reads),
                    ServiceLifetime.Singleton
                );
                services.ConfigureDbContext<PersonnelDbContext>(options =>
                    options.AddInterceptors(reads)
                );
            }
        );
        var leads = measured.GetRequiredService<IOrganizationUnitLeads>();
        Assert.Equal(
            [unlinked.Id, linked.Id],
            (await leads.ListCandidatesAsync(cancellationToken)).Select(person => person.Id)
        );
        Assert.Contains(reads.From("personnel.people"), read =>
            read.Sql.Contains("ORDER BY", StringComparison.Ordinal)
        );
        Assert.Contains(reads.From("access.memberships"), read =>
            read.Sql.Contains("ORDER BY", StringComparison.Ordinal)
        );
        reads.Clear();

        var assigned = await leads.ScheduleAsync(
            unit.Id,
            new(linked.Id, null, workspace.Today, null, workspace.Version),
            cancellationToken
        );
        Assert.Equal("Riley", Assert.Single(assigned.UnitLeads).PersonName);
        AssertPointReads(linked.Id, employee.Id);

        var access = setup.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(cancellationToken), row =>
            row.UserId == employee.Id
        );
        await access.SuspendMembershipAsync(employee.Id, member.Version, cancellationToken);
        foreach (var ineligible in new[] { linked.Id, draft.Id })
        {
            var error = await Assert.ThrowsAsync<AccessValidationException>(() =>
                leads.ScheduleAsync(
                    unit.Id,
                    new(ineligible, null, workspace.Today.AddDays(1), null, assigned.Version),
                    cancellationToken
                )
            );
            Assert.Equal("organization.structure.lead-person-required", error.Code);
        }

        reads.Clear();
        var successor = await leads.ScheduleAsync(
            unit.Id,
            new(unlinked.Id, null, workspace.Today.AddDays(1), null, assigned.Version),
            cancellationToken
        );
        Assert.Contains(successor.UnitLeads, lead => lead.PersonId == unlinked.Id);
        AssertPointReads(unlinked.Id, null);

        void AssertPointReads(Guid personId, Guid? linkedUserId)
        {
            var personRead = Assert.Single(reads.From("personnel.people"));
            Assert.Contains(personId, personRead.Parameters);
            Assert.Equal(4, personRead.Fields.Length);
            var membershipReads = reads.From("access.memberships").ToArray();
            Assert.All(membershipReads, read =>
                Assert.True(
                    read.Parameters.Contains(owner.Id)
                        || linkedUserId is { } userId && read.Parameters.Contains(userId),
                    read.Sql
                )
            );
            if (linkedUserId is { } expectedUserId)
                Assert.Contains(membershipReads, read => read.Parameters.Contains(expectedUserId));
        }
    }

    [Fact]
    public async Task ReportingLines_ReadingAndWritingNearUtcMidnight_OnlyReadsCalendarZone()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        var clock = new FixedClock(new(2026, 11, 20, 2, 0, 0, TimeSpan.Zero));
        await using var global = fixture.Services(owner.Id, null, clock: clock);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Narrow reporting reads", cancellationToken);
        await using var setup = fixture.Services(owner.Id, organization.Id, clock: clock);
        var access = setup.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(cancellationToken);
        await access.SaveWorkingCalendarAsync(
            new("America/New_York", calendar.WorkingDays.ToArray(), [], calendar.Version),
            cancellationToken
        );
        await GrantAsync(
            setup,
            owner.Id,
            OrganizationStructurePermissions.Manage,
            cancellationToken
        );
        await GrantAsync(setup, owner.Id, PersonnelPermissions.Manage, cancellationToken);
        await GrantAsync(
            setup,
            owner.Id,
            PersonnelPermissions.ManageReportingLines,
            cancellationToken
        );
        await CreateUnitAsync(setup, cancellationToken);
        var people = setup.GetRequiredService<IPeople>();
        var report = await RecordPersonAsync(people, "Report", cancellationToken);
        var manager = await RecordPersonAsync(people, "Manager", cancellationToken);

        var reads = new ReadRecorder();
        await using var measured = fixture.Services(
            owner.Id,
            organization.Id,
            clock: clock,
            configureServices: services =>
                services.ConfigureDbContext<AccessDbContext>(
                    options => options.AddInterceptors(reads),
                    ServiceLifetime.Singleton
                )
        );
        var localDate = new DateOnly(2026, 11, 19);
        var control = await measured
            .GetRequiredService<IOrganizationStructure>()
            .GetAsync(cancellationToken);
        Assert.Equal(localDate, control.Today);
        Assert.Contains(reads.From("access.organization_structures"), _ => true);
        Assert.Contains(reads.From("access.organization_structure_definitions"), _ => true);
        Assert.Contains(reads.From("access.organization_unit_leads"), _ => true);
        reads.Clear();

        var lines = measured.GetRequiredService<IPersonReportingLines>();
        var recorded = await lines.RecordAsync(
            report.Slug,
            new(manager.Id, localDate, localDate, 0),
            cancellationToken
        );
        Assert.Equal(localDate, recorded.Today);
        AssertCalendarOnly();
        reads.Clear();

        var managerView = await lines.GetAsync(manager.Slug, cancellationToken);
        Assert.Equal(localDate, managerView.Today);
        Assert.Equal(report.Id, Assert.Single(managerView.DirectReports).Id);
        AssertCalendarOnly();

        void AssertCalendarOnly()
        {
            Assert.Empty(reads.From("access.organization_structures"));
            Assert.Empty(reads.From("access.organization_structure_definitions"));
            Assert.Empty(reads.From("access.organization_unit_leads"));
            var zone = Assert.Single(reads.From("access.organizations"));
            Assert.Equal(["TimeZoneId"], zone.Fields);
            Assert.Contains(organization.Id, zone.Parameters);
        }
    }

    private static Task<BusinessPermissionGrant> GrantAsync(
        IServiceProvider services,
        Guid userId,
        string permission,
        CancellationToken cancellationToken
    ) =>
        services
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(userId, new(permission, true, 0), cancellationToken);

    private static Task<OrganizationStructureWorkspace> CreateUnitAsync(
        IServiceProvider services,
        CancellationToken cancellationToken
    ) =>
        services
            .GetRequiredService<IOrganizationStructure>()
            .CreateAsync(
                new(StructureDefinitionKind.Department, "Delivery", null, 0),
                cancellationToken
            );

    private static async Task<PersonDetail> RecordPersonAsync(
        IPeople people,
        string name,
        CancellationToken cancellationToken
    )
    {
        var draft = await people.CreateAsync(new(name, null), cancellationToken);
        return await people.ApplyAsync(draft.Slug, draft.Version, cancellationToken);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed record Read(string Sql, Guid[] Parameters, string[] Fields);

    private sealed class ReadRecorder : DbCommandInterceptor
    {
        private readonly List<Read> reads = [];

        public IEnumerable<Read> From(string relation) =>
            reads.Where(read => read.Sql.Contains($"{relation} ", StringComparison.Ordinal));

        public void Clear() => reads.Clear();

        public override ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default
        )
        {
            reads.Add(
                new(
                    command.CommandText,
                    command
                        .Parameters.Cast<DbParameter>()
                        .Select(parameter => parameter.Value)
                        .OfType<Guid>()
                        .ToArray(),
                    Enumerable.Range(0, result.FieldCount).Select(result.GetName).ToArray()
                )
            );
            return ValueTask.FromResult(result);
        }
    }
}

public sealed class PersonCandidateContractTests
{
    [Theory]
    [InlineData(PersonCandidateRelationship.YourResponsibleHr, 1, "your-responsible-hr")]
    [InlineData(PersonCandidateRelationship.SharedHrResponsibility, 2, "shared-hr-responsibility")]
    [InlineData(PersonCandidateRelationship.YouSupportAsHr, 3, "you-support-as-hr")]
    public void CandidateRelationship_JsonContract_PreservesWireLabel(
        PersonCandidateRelationship relationship,
        int value,
        string wireLabel
    )
    {
        Assert.Equal(
            $"\"{wireLabel}\"",
            JsonSerializer.Serialize(relationship, JsonSerializerOptions.Web)
        );
        Assert.Equal(value, (int)relationship);
    }
}
