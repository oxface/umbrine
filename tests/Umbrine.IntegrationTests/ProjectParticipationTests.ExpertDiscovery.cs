using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class ProjectParticipationTests
{
    [Fact]
    public async Task ExpertOpportunity_SelectedAndOrganizationAudience_AdmitsOnlyItsEmployees()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var setup = await SetupRequesterAsync("Expert opportunity audience", clock);
        await using var manager = await ExpertManagerAsync(setup, clock);
        var included = await AddLinkedMemberAsync(manager, "Morgan Vale");
        var excluded = await AddLinkedMemberAsync(manager, "Quinn Ash");
        var includedPerson = await PersonIdAsync(manager, included);
        var opportunities = manager.GetRequiredService<IExpertOpportunities>();
        var selected = await opportunities.PublishAsync(
            Opportunity(ExpertOpportunityAudience.SelectedPeople, includedPerson),
            Token
        );
        var everyone = await opportunities.PublishAsync(
            Opportunity(ExpertOpportunityAudience.Organization),
            Token
        );

        await using var includedScope = fixture.Services(
            included,
            setup.Organization,
            clock: clock
        );
        await using var excludedScope = fixture.Services(
            excluded,
            setup.Organization,
            clock: clock
        );
        var includedView = includedScope.GetRequiredService<IExpertOpportunities>();
        var excludedView = excludedScope.GetRequiredService<IExpertOpportunities>();

        Assert.Equal(
            new[] { selected.Id, everyone.Id }.Order(),
            (await includedView.BrowseAsync(Token)).Select(item => item.Id).Order()
        );
        Assert.Equal(everyone.Id, Assert.Single(await excludedView.BrowseAsync(Token)).Id);
        Assert.Empty(await opportunities.BrowseAsync(Token));

        // Answering loads the opportunity through the same audience.
        Assert.Equal(
            ExpertInterestStatus.Interested,
            (await includedView.ExpressInterestAsync(selected.Id, new(null), Token)).MyStatus
        );
        Assert.Equal(
            ExpertInterestStatus.Withdrawn,
            (await includedView.WithdrawInterestAsync(selected.Id, Token)).MyStatus
        );
        await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
            excludedView.ExpressInterestAsync(selected.Id, new(null), Token)
        );
        Assert.Equal(
            ExpertInterestStatus.Interested,
            (await excludedView.ExpressInterestAsync(everyone.Id, new(null), Token)).MyStatus
        );
    }

    [Fact]
    public async Task ExpertMatching_TechnologyExperience_FindsOnlyMatchingEntriesOfAdmittedPeople()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var setup = await SetupRequesterAsync("Expert technology matching", clock);
        await using var manager = await ExpertManagerAsync(setup, clock);
        var matching = await AddLinkedMemberAsync(manager, "Morgan Vale");
        var other = await AddLinkedMemberAsync(manager, "Quinn Ash");
        var matchingPerson = await PersonIdAsync(manager, matching);
        var otherPerson = await PersonIdAsync(manager, other);
        var cluster = await RecordAsync(matching, "Kubernetes", "PostgreSQL");
        await RecordAsync(matching, "Redis");
        await RecordAsync(other, "Terraform");

        var directory = manager.GetRequiredService<ITechnologyExperienceDirectory>();
        var found = Assert.Single(
            await directory.FindAsync([matchingPerson, otherPerson], ["kubernetes", "kafka"], Token)
        );
        Assert.Equal(matchingPerson, found.PersonId);
        Assert.Equal(cluster.Id, found.Experience.Id);
        Assert.Empty(await directory.FindAsync([matchingPerson, otherPerson], ["kafka"], Token));
        Assert.Empty(await directory.FindAsync([otherPerson], ["kubernetes"], Token));

        var candidate = Assert.Single(
            await manager
                .GetRequiredService<IExpertRequests>()
                .MatchCandidatesAsync(new(["K8s"], null, null), Token)
        );
        Assert.Equal(matchingPerson, candidate.PersonId);
        Assert.Equal("Kubernetes", Assert.Single(candidate.Experience!.MatchedTechnologies));

        async Task<TechnologyExperience> RecordAsync(Guid user, params string[] technologies)
        {
            await using var scope = fixture.Services(user, setup.Organization, clock: clock);
            return await scope
                .GetRequiredService<IMyTechnologyExperience>()
                .CreateAsync(
                    new(technologies, null, null, "Operate it", new(2035, 1, 1), null),
                    Token
                );
        }
    }

    private async Task<ServiceProvider> ExpertManagerAsync(RequesterSetup setup, TimeProvider clock)
    {
        var manager = fixture.Services(setup.Account, setup.Organization, clock: clock);
        await manager
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Account,
                new(ProjectPermissions.ManageExpertRequests, true, 0),
                Token
            );
        return manager;
    }

    private static async Task<Guid> PersonIdAsync(IServiceProvider services, Guid user) =>
        (await services.GetRequiredService<IPersonnelDirectory>().FindByUserAsync(user, Token))!.Id;

    private static PublishExpertOpportunity Opportunity(
        ExpertOpportunityAudience audience,
        params Guid[] people
    ) =>
        new(
            "Cluster discovery",
            "Prepare a discovery conversation",
            new(2035, 6, 20),
            new(2035, 6, 22),
            new(2035, 6, 18),
            audience,
            people
        );
}
