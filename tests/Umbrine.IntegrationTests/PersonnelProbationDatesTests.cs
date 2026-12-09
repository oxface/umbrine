using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonnelProbationDatesTests(FoundationFixture fixture)
{
    private static readonly DateOnly Planned = new(2026, 9, 1);
    private static readonly DateOnly Slipped = new(2026, 9, 15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_ReapplyAfterCancellation_CreatesNewCaseWithTheNewStartAndCheckIns()
    {
        await using var world = await StartAsync();
        var first = await world.ApplyAsync();
        Assert.Equal(Planned, first.Case.StartOn);
        Assert.Equal(new DateOnly(2026, 9, 30), Assert.Single(first.CheckIns).On);

        await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(world.ChecklistVersion, Slipped),
            Token
        );
        var cancelled = await world.Probations.CancelAsync(
            first.Case.Id,
            new("Start date moved", first.Version),
            Token
        );
        var second = await world.ApplyAsync(Slipped);

        Assert.NotEqual(first.Case.Id, second.Case.Id);
        Assert.Equal(ProbationState.Active, second.Case.State);
        Assert.Equal(Slipped, second.Case.StartOn);
        Assert.Equal(Slipped.AddDays(90), second.Case.EndOn);
        Assert.Equal(Slipped.AddDays(29), Assert.Single(second.CheckIns).On);
        var cases = await world.Probations.ListAsync(Token);
        Assert.Equal(2, cases.Count);
        Assert.Contains(cases, item =>
            item.Id == first.Case.Id && item.State == ProbationState.Cancelled
        );
        var kept = await world.Probations.GetAsync(first.Case.Id, Token);
        Assert.Equal(ProbationState.Cancelled, kept.Case.State);
        Assert.Equal(Planned, kept.Case.StartOn);
        Assert.Equal(cancelled.History.Count, kept.History.Count);
    }

    [Fact]
    public async Task Unit_ReapplyWhileCaseIsActive_ReturnsTheExistingCase()
    {
        await using var world = await StartAsync();
        var first = await world.ApplyAsync();

        var again = await world.ApplyAsync();

        Assert.Equal(first.Case.Id, again.Case.Id);
        Assert.Single(await world.Probations.ListAsync(Token));
    }

    [Fact]
    public async Task Unit_ReapplyTwiceAfterCancellation_ReturnsTheReplacementCase()
    {
        await using var world = await StartAsync();
        var first = await world.ApplyAsync();
        await world.Probations.CancelAsync(first.Case.Id, new("Stop", first.Version), Token);
        var second = await world.ApplyAsync();
        Assert.NotEqual(first.Case.Id, second.Case.Id);

        var third = await world.ApplyAsync();

        Assert.Equal(second.Case.Id, third.Case.Id);
        Assert.Equal(2, (await world.Probations.ListAsync(Token)).Count);
    }

    [Fact]
    public async Task Unit_JoiningDateChange_WarnsOnlyWhileProbationIsActive()
    {
        await using var world = await StartAsync();

        var none = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(world.ChecklistVersion, Slipped),
            Token
        );
        Assert.Equal(Slipped, none.Employment?.StartOn);
        Assert.Null(none.ProbationWarning);

        var back = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(none.Case!.Version, Planned),
            Token
        );
        var item = await world.ApplyAsync();
        Assert.Null(back.ProbationWarning);
        Assert.Null((await world.Onboarding.GetAsync(world.Person.Slug, Token)).ProbationWarning);

        var warned = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(back.Case!.Version, Slipped),
            Token
        );
        Assert.Equal(new(item.Case.Id, Planned), warned.ProbationWarning);
        Assert.Equal(
            warned.ProbationWarning,
            (await world.Onboarding.GetAsync(world.Person.Slug, Token)).ProbationWarning
        );

        var restored = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(warned.Case!.Version, Planned),
            Token
        );
        Assert.Null(restored.ProbationWarning);

        var moved = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(restored.Case!.Version, Slipped),
            Token
        );
        Assert.NotNull(moved.ProbationWarning);
        await world.Probations.CancelAsync(item.Case.Id, new("Redo", item.Version), Token);
        Assert.Null((await world.Onboarding.GetAsync(world.Person.Slug, Token)).ProbationWarning);
    }

    [Fact]
    public async Task Unit_JoiningDateWarning_IsHiddenFromHrWithoutProbationPermission()
    {
        await using var world = await StartAsync();
        await world.ApplyAsync();
        var moved = await world.Onboarding.ChangeAnchorAsync(
            world.Person.Slug,
            new(world.ChecklistVersion, Slipped),
            Token
        );
        Assert.NotNull(moved.ProbationWarning);

        foreach (
            var permission in new[]
            {
                ProbationPermissions.Prepare,
                ProbationPermissions.Decide,
                ProbationPermissions.Extend,
                ProbationPermissions.Cancel,
            }
        )
            await world.Grants.ChangeAsync(world.Owner, new(permission, false, 1), Token);

        var hidden = await world.Onboarding.GetAsync(world.Person.Slug, Token);
        Assert.Null(hidden.ProbationWarning);
    }

    private async Task<World> StartAsync()
    {
        var token = Token;
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Probation dates {Guid.NewGuid():N}", token);
        var scope = fixture.Services(owner, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
                ProbationPermissions.MaintainPresets,
                ProbationPermissions.Prepare,
                ProbationPermissions.Decide,
                ProbationPermissions.Extend,
                ProbationPermissions.Cancel,
            }
        )
            await grants.ChangeAsync(owner, new(permission, true, 0), token);

        var employment = await scope
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(new(Guid.NewGuid(), new("Alex", null), Planned), null, token);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(employment.PersonSlug, token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner, true, person.Version),
            token
        );

        var onboarding = scope.GetRequiredService<IOnboarding>();
        var probations = scope.GetRequiredService<IProbations>();
        var checklistPreset = await onboarding.CreatePresetAsync(
            new("Joining", [new("Prepare laptop", -1, ChecklistActivityKind.External)], 0),
            token
        );
        var draft = (
            await onboarding.CreateDraftAsync(
                person.Slug,
                new(employment.Id, checklistPreset.Id, checklistPreset.Version),
                token
            )
        ).Case!;
        var revised = (
            await onboarding.ReviseDraftAsync(
                person.Slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(item => new ChecklistActivityInput(
                            item.Id,
                            item.Title,
                            item.Kind,
                            owner,
                            item.DueOn
                        ))
                        .ToArray()
                ),
                token
            )
        ).Case!;
        var started = (await onboarding.StartAsync(person.Slug, new(revised.Version), token)).Case!;
        var probationPreset = await probations.CreatePresetAsync(
            new(
                "Standard probation",
                91,
                new(
                    "Settle into the team",
                    [new("First-month check-in", 30)],
                    new(
                        14,
                        0,
                        ProbationReviewScope.ManualFull,
                        null,
                        null,
                        [new("Self-assessment", ProbationStageRole.Employee)]
                    )
                )
            ),
            token
        );
        return new(
            scope,
            grants,
            owner,
            person,
            employment.Id,
            onboarding,
            probations,
            probationPreset,
            started.Version,
            token
        );
    }

    private sealed class World(
        ServiceProvider scope,
        IBusinessPermissions grants,
        Guid owner,
        PersonDetail person,
        Guid periodId,
        IOnboarding onboarding,
        IProbations probations,
        ProbationPreset preset,
        long checklistVersion,
        CancellationToken token
    ) : IAsyncDisposable
    {
        public IBusinessPermissions Grants => grants;
        public Guid Owner => owner;
        public PersonDetail Person => person;
        public IOnboarding Onboarding => onboarding;
        public IProbations Probations => probations;
        public long ChecklistVersion => checklistVersion;

        public Task<ProbationCaseDetail> ApplyAsync(DateOnly? startOn = null) =>
            probations.ApplyPresetAsync(
                new(person.Slug, preset.Id, preset.Version, startOn ?? Planned, null, periodId),
                token
            );

        public ValueTask DisposeAsync() => scope.DisposeAsync();
    }
}
