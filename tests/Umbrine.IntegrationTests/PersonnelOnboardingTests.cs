using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonnelOnboardingTests(FoundationFixture fixture)
{
    [Fact]
    public async Task Onboarding_ConfirmedHire_TracksAssignedAndAutomaticWorkThroughClosure()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Onboarding Aster", token);
        await using var hr = fixture.Services(owner.Id, organization.Id);
        var permissions = hr.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.ManageReportingLines,
                OnboardingPermissions.MaintainPresets,
                OnboardingPermissions.Manage,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(permission, true, 0), token);

        var worker = await AdmitAsync(hr, token);
        var outsider = await AdmitAsync(hr, token);
        await using var assigneeScope = fixture.Services(worker, organization.Id);
        await using var outsiderScope = fixture.Services(outsider, organization.Id);
        var inbox = assigneeScope.GetRequiredService<IOnboardingInbox>();
        var outsiderInbox = outsiderScope.GetRequiredService<IOnboardingInbox>();
        var notices = assigneeScope.GetRequiredService<IMyChecklistNotifications>();
        var outsiderNotices = outsiderScope.GetRequiredService<IMyChecklistNotifications>();
        var onboarding = hr.GetRequiredService<IOnboarding>();
        var hiring = hr.GetRequiredService<IConfirmedHireEmployment>();
        var people = hr.GetRequiredService<IPeople>();
        var calendars = hr.GetRequiredService<IOrganizationAccess>();
        var calendar = await calendars.GetWorkingCalendarAsync(token);
        var today = (await hr.GetRequiredService<IOrganizationStructure>().GetAsync(token)).Today;
        var join = today.AddDays(14);
        while (join.DayOfWeek != DayOfWeek.Monday)
            join = join.AddDays(1);

        await calendars.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(join.AddDays(-3), "Company holiday", null)],
                calendar.Version
            ),
            token
        );

        var template = await onboarding.CreatePresetAsync(
            new(
                "New engineer",
                [
                    new("Prepare external access", -1, ChecklistActivityKind.External),
                    new("Assign a direct manager", 0, ChecklistActivityKind.DirectManager),
                ],
                0
            ),
            token
        );
        var employment = await hiring.RecordAsync(
            new(Guid.NewGuid(), new("Riley Morgan", null), join),
            null,
            token
        );
        var person = await people.GetAsync(employment.PersonSlug, token);
        Assert.Null(person.LinkedAccount);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            onboarding.GetAsync(person.Slug, token)
        );
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            token
        );
        var ready = await onboarding.GetAsync(person.Slug, token);
        Assert.Equal(employment.Id, ready.Employment?.Id);
        var draft = (
            await onboarding.CreateDraftAsync(
                person.Slug,
                new(employment.Id, template.Id, template.Version),
                token
            )
        ).Case!;
        Assert.Equal(join.AddDays(-4), draft.Activities[0].DueOn);
        Assert.Equal(ChecklistState.Draft, draft.State);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            onboarding.CreateDraftAsync(
                person.Slug,
                new(employment.Id, template.Id, template.Version),
                token
            )
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            onboarding.StartAsync(person.Slug, new(draft.Version), token)
        );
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
                            worker,
                            item.DueOn
                        ))
                        .ToArray()
                ),
                token
            )
        ).Case!;
        Assert.Empty(await inbox.ListAsync(token));
        Assert.Empty(await notices.ListCurrentAsync(token));

        var active = (await onboarding.StartAsync(person.Slug, new(revised.Version), token)).Case!;
        var activities = await inbox.ListAsync(token);
        Assert.Equal(2, activities.Count);
        var external = Assert.Single(
            activities,
            item => item.Kind == ChecklistActivityKind.External
        );
        var managerTask = Assert.Single(
            activities,
            item => item.Kind == ChecklistActivityKind.DirectManager
        );
        Assert.Empty(await outsiderInbox.ListAsync(token));
        Assert.Empty(await outsiderNotices.ListCurrentAsync(token));
        var assignments = await notices.ListCurrentAsync(token);
        Assert.Equal(2, assignments.Count);
        var initialManager = Assert.Single(
            assignments,
            notice => notice.Key.ActivityId == managerTask.ActivityId
        );
        Assert.Equal(ChecklistPurpose.Onboarding, initialManager.Key.Purpose);
        Assert.NotNull(initialManager.ActivityAt);
        Assert.Equal(external, await inbox.GetPendingAsync(external.ActivityId, token));
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            outsiderInbox.GetPendingAsync(external.ActivityId, token)
        );
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            outsiderNotices.MarkReadAsync(initialManager.Key, token)
        );
        await notices.MarkReadAsync(initialManager.Key, token);
        Assert.True(
            Assert
                .Single(
                    await notices.ListCurrentAsync(token),
                    notice => notice.Key == initialManager.Key
                )
                .IsRead
        );

        var delivery = assigneeScope.GetRequiredService<IChecklistNotificationEmailDelivery>();
        var delivered = new Dictionary<string, ChecklistNotificationKey>();
        Task<bool> Send(
            string messageId,
            ChecklistNotification notice,
            CancellationToken cancellationToken
        )
        {
            delivered.Add(messageId, notice.Key);
            return Task.FromResult(true);
        }

        await delivery.DeliverAsync(Send, token);
        await delivery.DeliverAsync(Send, token);
        Assert.Equal(2, delivered.Count);

        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            outsiderInbox.ConfirmExternalAsync(external.ActivityId, token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            inbox.ConfirmExternalAsync(managerTask.ActivityId, token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            onboarding.CloseAsync(person.Slug, new(active.Version), token)
        );
        await inbox.ConfirmExternalAsync(external.ActivityId, token);
        await inbox.ConfirmExternalAsync(external.ActivityId, token);
        Assert.Equal(initialManager.Key, Assert.Single(await notices.ListCurrentAsync(token)).Key);
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            inbox.GetPendingAsync(external.ActivityId, token)
        );
        Assert.Equal(
            managerTask.ActivityId,
            Assert.Single(await inbox.ListAsync(token)).ActivityId
        );

        await using var freshHr = fixture.Services(owner.Id, organization.Id);
        var managerPeople = freshHr.GetRequiredService<IPeople>();
        var coordinator = freshHr.GetRequiredService<IOnboarding>();
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            coordinator.CloseAsync(person.Slug, new(active.Version), token)
        );
        var manager = await managerPeople.CreateAsync(new("Jordan Vale", null), token);
        manager = await managerPeople.ApplyAsync(manager.Slug, manager.Version, token);
        var managers = freshHr.GetRequiredService<IPersonReportingLines>();
        var reporting = await managers.RecordAsync(
            person.Slug,
            new(manager.Id, join, null, 0),
            token
        );
        Assert.Empty(await inbox.ListAsync(token));
        Assert.Empty(await notices.ListCurrentAsync(token));
        var allDone = (await coordinator.GetAsync(person.Slug, token)).Case!;
        Assert.Equal(ChecklistState.Active, allDone.State);
        Assert.All(allDone.Activities, activity => Assert.NotNull(activity.CompletedAt));

        var reopened = await managers.CancelAsync(
            person.Slug,
            Assert.Single(reporting.Periods).Id,
            new(reporting.Version),
            token
        );
        Assert.Equal(
            managerTask.ActivityId,
            Assert.Single(await inbox.ListAsync(token)).ActivityId
        );
        var reopenedNotice = Assert.Single(await notices.ListCurrentAsync(token));
        Assert.Equal(managerTask.ActivityId, reopenedNotice.Key.ActivityId);
        Assert.NotEqual(initialManager.Key, reopenedNotice.Key);
        Assert.False(reopenedNotice.IsRead);
        await delivery.DeliverAsync(Send, token);
        Assert.Contains(reopenedNotice.Key, delivered.Values);
        Assert.Equal(3, delivered.Count);

        var blocked = (await coordinator.GetAsync(person.Slug, token)).Case!;
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            coordinator.CloseAsync(person.Slug, new(blocked.Version), token)
        );
        await managers.RecordAsync(
            person.Slug,
            new(manager.Id, join, null, reopened.Version),
            token
        );
        var completed = (await coordinator.GetAsync(person.Slug, token)).Case!;
        var closed = (
            await coordinator.CloseAsync(person.Slug, new(completed.Version), token)
        ).Case!;
        Assert.Equal(ChecklistState.Closed, closed.State);
        Assert.Single(closed.History, entry => entry.Action == "onboarding.external-confirmed");
        Assert.Contains(closed.History, entry => entry.Action == "onboarding.manager-reopened");
        Assert.Equal(
            2,
            closed.History.Count(entry => entry.Action == "onboarding.manager-satisfied")
        );
        Assert.Null((await people.GetAsync(person.Slug, token)).LinkedAccount);
    }

    [Fact]
    public async Task Onboarding_Cancellation_RemovesPendingWorkAndRetainsCompletion()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Onboarding Cedar", token);
        await using var hr = fixture.Services(owner.Id, organization.Id);
        var permissions = hr.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(permission, true, 0), token);

        var onboarding = hr.GetRequiredService<IOnboarding>();
        var preset = await onboarding.CreatePresetAsync(
            new(
                "Starter",
                [
                    new("Prepare laptop", 0, ChecklistActivityKind.External),
                    new("Record manager", 0, ChecklistActivityKind.DirectManager),
                ],
                0
            ),
            token
        );
        var employment = await hr.GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(
                new(Guid.NewGuid(), new("Riley Morgan", null), new(2026, 12, 7)),
                null,
                token
            );
        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(employment.PersonSlug, token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            token
        );
        var draft = (
            await onboarding.CreateDraftAsync(
                person.Slug,
                new(employment.Id, preset.Id, preset.Version),
                token
            )
        ).Case!;
        var edited = (
            await onboarding.ReviseDraftAsync(
                person.Slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(item => new ChecklistActivityInput(
                            item.Id,
                            item.Title,
                            item.Kind,
                            owner.Id,
                            item.DueOn
                        ))
                        .ToArray()
                ),
                token
            )
        ).Case!;
        await onboarding.StartAsync(person.Slug, new(edited.Version), token);
        var inbox = hr.GetRequiredService<IOnboardingInbox>();
        var tasks = await inbox.ListAsync(token);
        await inbox.ConfirmExternalAsync(
            Assert.Single(tasks, item => item.Kind == ChecklistActivityKind.External).ActivityId,
            token
        );
        var active = (await onboarding.GetAsync(person.Slug, token)).Case!;
        var cancelled = (
            await onboarding.CancelAsync(person.Slug, new(active.Version, "Hire withdrew"), token)
        ).Case!;
        Assert.Equal(ChecklistState.Cancelled, cancelled.State);
        Assert.Single(cancelled.Activities, item => item.CompletedAt.HasValue);
        Assert.Equal(
            "Hire withdrew",
            Assert.Single(cancelled.History, entry => entry.Action == "onboarding.cancelled").Note
        );
        Assert.Empty(await inbox.ListAsync(token));
        Assert.Empty(
            await hr.GetRequiredService<IMyChecklistNotifications>().ListCurrentAsync(token)
        );
    }

    private async Task<Guid> AdmitAsync(ServiceProvider hr, CancellationToken token)
    {
        var actor = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await hr.GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, token);
        await using var recipient = fixture.Services(actor.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, token);
        return actor.Id;
    }
}
