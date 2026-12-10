using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ChecklistDateChangesTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Onboarding_JoiningDateCrossesManagerStart_ProposesOnlyForUnfinishedPresetWork(
        bool managerStartsOnNewDate
    )
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Onboarding manager dates", token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.ManageReportingLines,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), token);

        var beforeManager = new DateOnly(2025, 1, 13);
        var withManager = new DateOnly(2025, 1, 20);
        var prior = managerStartsOnNewDate ? beforeManager : withManager;
        var latest = managerStartsOnNewDate ? withManager : beforeManager;
        var manualDue = new DateOnly(2025, 1, 24);
        var employment = await scope
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(new(Guid.NewGuid(), new("Riley", null), prior), null, token);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(employment.PersonSlug, token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            token
        );
        var manager = await people.CreateAsync(new("Jordan Vale", null), token);
        manager = await people.ApplyAsync(manager.Slug, manager.Version, token);
        await scope
            .GetRequiredService<IPersonReportingLines>()
            .RecordAsync(person.Slug, new(manager.Id, withManager, null, 0), token);

        var onboarding = scope.GetRequiredService<IOnboarding>();
        var preset = await onboarding.CreatePresetAsync(
            new(
                "Manager work",
                [
                    new("Preset manager deadline", 0, ChecklistActivityKind.DirectManager),
                    new("Manual manager deadline", 0, ChecklistActivityKind.DirectManager),
                ],
                0
            ),
            token
        );
        var draft = (
            await onboarding.CreateDraftAsync(
                person.Slug,
                new(employment.Id, preset.Id, preset.Version),
                token
            )
        ).Case!;
        var revised = (
            await onboarding.ReviseDraftAsync(
                person.Slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(
                            (activity, index) =>
                                new ChecklistActivityInput(
                                    activity.Id,
                                    activity.Title,
                                    activity.Kind,
                                    owner.Id,
                                    index == 1 ? manualDue : activity.DueOn
                                )
                        )
                        .ToArray()
                ),
                token
            )
        ).Case!;
        var active = (await onboarding.StartAsync(person.Slug, new(revised.Version), token)).Case!;
        Assert.All(active.Activities, activity =>
            Assert.Equal(!managerStartsOnNewDate, activity.CompletedAt.HasValue)
        );

        var changed = (
            await onboarding.ChangeAnchorAsync(person.Slug, new(active.Version, latest), token)
        ).Case!;
        await using var fresh = fixture.Services(owner.Id, organization.Id);
        var saved = (
            await fresh.GetRequiredService<IOnboarding>().GetAsync(person.Slug, token)
        ).Case!;
        Assert.Equal(latest, saved.AnchorOn);
        Assert.Equal(
            changed.Activities.Select(activity => (activity.DueOn, activity.ProposedDueOn)),
            saved.Activities.Select(activity => (activity.DueOn, activity.ProposedDueOn))
        );
        Assert.All(saved.Activities, activity =>
            Assert.Equal(managerStartsOnNewDate, activity.CompletedAt.HasValue)
        );
        var presetActivity = saved.Activities[0];
        Assert.Equal(prior, presetActivity.DueOn);
        Assert.Equal(manualDue, saved.Activities[1].DueOn);
        Assert.Null(saved.Activities[1].ProposedDueOn);

        var dateChange = Assert.Single(saved.History, entry =>
            entry.Action == "onboarding.date-changed"
        );
        Assert.Equal(prior, dateChange.PreviousDate);
        Assert.Equal(latest, dateChange.NewDate);
        if (managerStartsOnNewDate)
        {
            Assert.Null(presetActivity.ProposedDueOn);
            Assert.Empty(dateChange.DeadlineChanges!);
        }
        else
        {
            Assert.Equal(latest, presetActivity.ProposedDueOn);
            Assert.Equal(
                new ChecklistDeadlineChange(presetActivity.Id, presetActivity.Title, prior, latest),
                Assert.Single(dateChange.DeadlineChanges!)
            );
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActiveChecklist_DateChange_KeepsEffectiveDatesUntilReview(bool offboarding)
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Checklist dates", token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var access = scope.GetRequiredService<IOrganizationAccess>();
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
                OffboardingPermissions.Manage,
                OffboardingPermissions.MaintainPresets,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), token);

        var first = new DateOnly(2025, 1, 13);
        var prior = offboarding ? new DateOnly(2025, 2, 14) : first;
        var latest = new DateOnly(2025, 2, 24);
        var hire = scope.GetRequiredService<IConfirmedHireEmployment>();
        var source = new ConfirmedHireSource(Guid.NewGuid(), new("Riley", null), first);
        var employment = await hire.RecordAsync(source, null, token);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(employment.PersonSlug, token);
        var periodId = offboarding ? employment.Id : (Guid?)null;
        IEmploymentChecklists cases = offboarding
            ? scope.GetRequiredService<IOffboarding>()
            : scope.GetRequiredService<IOnboarding>();
        IEmploymentChecklistInbox inbox = offboarding
            ? scope.GetRequiredService<IOffboardingInbox>()
            : scope.GetRequiredService<IOnboardingInbox>();

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            cases.ChangeAnchorAsync(person.Slug, new(1, latest), token, periodId)
        );
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{employee.Id:N}@example.test";
        var invitation = await scope
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, token);
        await using var recipient = fixture.Services(employee.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, token);
        person = await people.LinkAccountAsync(
            person.Slug,
            new(employee.Id, person.Version),
            token
        );
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            token
        );

        DateTimeOffset? cutoff = null;
        if (offboarding)
        {
            await scope
                .GetRequiredService<IPersonEmployment>()
                .RecordEndAsync(
                    person.Slug,
                    employment.Id,
                    new(prior, DepartureReason.Resignation, null),
                    token
                );
            var membership = (await access.ListMembersAsync(token)).Single(member =>
                member.UserId == employee.Id
            );
            cutoff = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2), TimeSpan.Zero);
            await access.ScheduleMembershipSuspensionAsync(
                employee.Id,
                new(
                    membership.Version,
                    DateOnly.FromDateTime(cutoff.Value.DateTime),
                    TimeOnly.MinValue,
                    "UTC"
                ),
                token
            );
        }

        var calendar = await access.GetWorkingCalendarAsync(token);
        await access.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(latest.AddDays(-3), "Holiday", null)],
                calendar.Version
            ),
            token
        );
        var preset = await cases.CreatePresetAsync(
            new(
                "Work",
                [
                    new("Preset date", -1, ChecklistActivityKind.External),
                    new("Override in draft", 0, ChecklistActivityKind.External),
                    new("Completed", 0, ChecklistActivityKind.External),
                    new("Override during review", 0, ChecklistActivityKind.External),
                ],
                0
            ),
            token
        );
        var draft = (
            await cases.CreateDraftAsync(
                person.Slug,
                new(employment.Id, preset.Id, preset.Version),
                token,
                periodId
            )
        ).Case!;
        var revised = (
            await cases.ReviseDraftAsync(
                person.Slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(item => new ChecklistActivityInput(
                            item.Id,
                            item.Title,
                            item.Kind,
                            owner.Id,
                            item.Title == "Override in draft" ? prior.AddDays(2) : item.DueOn
                        ))
                        .ToArray()
                ),
                token,
                periodId
            )
        ).Case!;
        await cases.StartAsync(person.Slug, new(revised.Version), token, periodId);
        await inbox.ConfirmExternalAsync(draft.Activities[2].Id, token);
        var active = (await cases.GetAsync(person.Slug, token, periodId)).Case!;
        var workspace = await cases.ChangeAnchorAsync(
            person.Slug,
            new(active.Version, latest),
            token,
            periodId
        );
        Assert.Equal(
            latest,
            offboarding ? workspace.Employment?.EndOn : workspace.Employment?.StartOn
        );
        var proposal = workspace.Case!;
        Assert.Equal(cutoff, proposal.AccessCutoffToReview);
        Assert.Equal(cutoff, workspace.MembershipAccess?.SuspensionAt);
        Assert.Equal(active.Activities[0].DueOn, proposal.Activities[0].DueOn);
        Assert.Equal(latest.AddDays(-4), proposal.Activities[0].ProposedDueOn);
        Assert.Null(proposal.Activities[1].ProposedDueOn);
        Assert.Null(proposal.Activities[2].ProposedDueOn);
        Assert.Equal(active.Activities[2].CompletedAt, proposal.Activities[2].CompletedAt);
        Assert.Contains(await inbox.ListAsync(token), row =>
            row.ActivityId == proposal.Activities[0].Id && row.DueOn == active.Activities[0].DueOn
        );
        var adjusted = (
            await cases.AdjustDeadlineAsync(
                person.Slug,
                new(proposal.Version, proposal.Activities[3].Id, latest.AddDays(3)),
                token,
                periodId
            )
        ).Case!;
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            cases.ApplyProposedDeadlinesAsync(person.Slug, new(proposal.Version), token, periodId)
        );
        var applied = (
            await cases.ApplyProposedDeadlinesAsync(
                person.Slug,
                new(adjusted.Version),
                token,
                periodId
            )
        ).Case!;
        Assert.Equal(latest.AddDays(-4), applied.Activities[0].DueOn);
        Assert.Equal(prior.AddDays(2), applied.Activities[1].DueOn);
        Assert.Equal(prior, applied.Activities[2].DueOn);
        Assert.Equal(latest.AddDays(3), applied.Activities[3].DueOn);
        Assert.All(applied.Activities, item => Assert.Null(item.ProposedDueOn));
        var actionPrefix = offboarding ? "offboarding" : "onboarding";
        Assert.Contains(applied.History, entry =>
            entry.Action == actionPrefix + ".date-changed"
            && entry.PreviousDate == prior
            && entry.NewDate == latest
            && entry.SuspensionAt == cutoff
        );
        Assert.Single(
            applied
                .History.Single(entry => entry.Action == actionPrefix + ".deadlines-applied")
                .DeadlineChanges!
        );
        Assert.Equal(
            offboarding ? first : latest,
            (await hire.RecordAsync(source, person.Slug, token)).StartOn
        );
    }
}
