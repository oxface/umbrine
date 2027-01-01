using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonnelOffboardingTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Offboarding_EndedEmployment_PublishesAssignedWorkAndRetainsHistory(
        bool cancel
    )
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Departure checklist", token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var key in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OffboardingPermissions.Manage,
                OffboardingPermissions.MaintainPresets,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(key, true, 0), token);

        var hiring = scope.GetRequiredService<IConfirmedHireEmployment>();
        var people = scope.GetRequiredService<IPeople>();
        var onboarding = scope.GetRequiredService<IOnboarding>();
        var offboarding = scope.GetRequiredService<IOffboarding>();
        var inbox = scope.GetRequiredService<IOffboardingInbox>();
        var notices = scope.GetRequiredService<IMyChecklistNotifications>();
        var drafting = scope.GetRequiredService<IChecklistDraftAssistant>();
        var onboardingInbox = scope.GetRequiredService<IOnboardingInbox>();
        var start = new DateOnly(2025, 1, 13);
        var end = new DateOnly(2025, 7, 11);
        var profile = new PersonProfile("Riley Morgan", null);
        var period = await hiring.RecordAsync(new(Guid.NewGuid(), profile, start), null, token);
        var person = await people.GetAsync(period.PersonSlug, token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            offboarding.GetAsync(person.Slug, token, period.Id)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            drafting.GetAsync(person.Slug, ChecklistPurpose.Offboarding, period.Id, token)
        );
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            token
        );
        var preset = await offboarding.CreatePresetAsync(
            new(
                "Engineering departure",
                [
                    new("Handover notes", -1, ChecklistActivityKind.External),
                    new("Return equipment", 1, ChecklistActivityKind.External),
                ],
                0,
                DepartureReason.Redundancy
            ),
            token
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            offboarding.CreatePresetAsync(
                new(
                    "Wrong purpose",
                    [new("Assign a manager", 0, ChecklistActivityKind.DirectManager)],
                    0
                ),
                token
            )
        );

        Assert.Empty(await onboarding.ListPresetsAsync(token));
        var otherPreset = await onboarding.CreatePresetAsync(
            new("New employee", [new("Prepare workspace", 0, ChecklistActivityKind.External)], 0),
            token
        );
        var tagged = Assert.Single(await offboarding.ListPresetsAsync(token), row =>
            row.Id == preset.Id
        );
        Assert.Equal(DepartureReason.Redundancy, tagged.DepartureReason);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            onboarding.CreatePresetAsync(
                new(
                    "Invalid applicability",
                    [new("Prepare workspace", 0, ChecklistActivityKind.External)],
                    0,
                    DepartureReason.Resignation
                ),
                token
            )
        );
        var request = new CreateChecklistDraft(period.Id, preset.Id, preset.Version);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            offboarding.CreateDraftAsync(person.Slug, request, token, period.Id)
        );
        await onboarding.CreateDraftAsync(
            person.Slug,
            new(period.Id, otherPreset.Id, otherPreset.Version),
            token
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
        var current = await people.GetAsync(person.Slug, token);
        await people.LinkAccountAsync(person.Slug, new(employee.Id, current.Version), token);
        var access = scope.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(token);
        await access.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(end.AddDays(3), "Company holiday", null)],
                calendar.Version
            ),
            token
        );
        var employment = scope.GetRequiredService<IPersonEmployment>();
        await employment.RecordEndAsync(
            person.Slug,
            period.Id,
            new(end, DepartureReason.Redundancy, null),
            token
        );
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            offboarding.CreateDraftAsync(
                person.Slug,
                new(period.Id, otherPreset.Id, otherPreset.Version),
                token,
                period.Id
            )
        );

        var member = (await access.ListMembersAsync(token)).Single(item =>
            item.UserId == employee.Id
        );
        var cutoff = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2), TimeSpan.Zero);
        await access.ScheduleMembershipSuspensionAsync(
            employee.Id,
            new(member.Version, DateOnly.FromDateTime(cutoff.DateTime), TimeOnly.MinValue, "UTC"),
            token
        );
        var available = await offboarding.GetAsync(person.Slug, token, period.Id);
        Assert.Equal(DepartureReason.Redundancy, available.Employment?.DepartureReason);
        Assert.Equal(new(true, cutoff, "UTC"), available.MembershipAccess);
        var onboardingWorkspace = await onboarding.GetAsync(person.Slug, token);
        Assert.Null(onboardingWorkspace.Employment?.DepartureReason);
        Assert.Null(onboardingWorkspace.MembershipAccess);

        var draft = (
            await offboarding.CreateDraftAsync(person.Slug, request, token, period.Id)
        ).Case!;
        Assert.Equal(end, draft.AnchorOn);
        Assert.Equal(end.AddDays(-1), draft.Activities[0].DueOn);
        Assert.Equal(end.AddDays(4), draft.Activities[1].DueOn);

        if (!cancel)
        {
            Assert.False(
                (
                    await drafting.GetAsync(
                        person.Slug,
                        ChecklistPurpose.Offboarding,
                        period.Id,
                        token
                    )
                ).IsConfigured
            );
            await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
            using var modelCalls = new ModelCallTransactions(fixture);
            var first = await drafting.SendAsync(
                person.Slug,
                ChecklistPurpose.Offboarding,
                period.Id,
                new("Suggest a handover activity", draft.Version, 0, false),
                token
            );
            Assert.True(first.IsConfigured);
            Assert.Equal(
                "Prepare handover summary",
                Assert.Single(Assert.Single(first.Conversation!.Turns).Suggestions)
            );
            await using var reopened = fixture.Services(owner.Id, organization.Id);
            var reopenedDrafting = reopened.GetRequiredService<IChecklistDraftAssistant>();
            var resumed = (
                await reopenedDrafting.GetAsync(
                    person.Slug,
                    ChecklistPurpose.Offboarding,
                    period.Id,
                    token
                )
            ).Conversation!;
            Assert.Equal(first.Conversation.Version, resumed.Version);
            await fixture.SetInferenceLimit(organization.Id.ToString("D"), 0, 0);
            var disabled = await reopenedDrafting.GetAsync(
                person.Slug,
                ChecklistPurpose.Offboarding,
                period.Id,
                token
            );
            Assert.False(disabled.IsConfigured);
            Assert.Equal(resumed.Version, disabled.Conversation!.Version);
            await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
            var refined = await reopenedDrafting.SendAsync(
                person.Slug,
                ChecklistPurpose.Offboarding,
                period.Id,
                new("Make it shared", draft.Version, resumed.Version, false),
                token
            );
            Assert.Equal(2, refined.Conversation!.Turns.Count);
            modelCalls.AssertNoneOpen();
            Assert.Equal(
                "Prepare shared handover summary",
                Assert.Single(refined.Conversation.Turns[1].Suggestions)
            );
            await Assert.ThrowsAsync<PersonnelConflictException>(() =>
                reopenedDrafting.SendAsync(
                    person.Slug,
                    ChecklistPurpose.Offboarding,
                    period.Id,
                    new("Stale conversation", draft.Version, resumed.Version, false),
                    token
                )
            );
            Assert.Equal(
                2,
                (await offboarding.GetAsync(person.Slug, token, period.Id)).Case!.Activities.Count
            );
            Assert.Empty(await inbox.ListAsync(token));
        }

        var revised = (
            await offboarding.ReviseDraftAsync(
                person.Slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(row => new ChecklistActivityInput(
                            row.Id,
                            row.Title,
                            row.Kind,
                            owner.Id,
                            row.DueOn
                        ))
                        .ToArray()
                ),
                token,
                period.Id
            )
        ).Case!;
        Assert.Empty(await inbox.ListAsync(token));
        Assert.Empty(await notices.ListCurrentAsync(token));

        var active = (
            await offboarding.StartAsync(person.Slug, new(revised.Version), token, period.Id)
        ).Case!;
        Assert.Equal(2, (await inbox.ListAsync(token)).Count);
        Assert.All(await notices.ListCurrentAsync(token), notice =>
        {
            Assert.Equal(ChecklistPurpose.Offboarding, notice.Key.Purpose);
            Assert.NotNull(notice.ActivityAt);
        });
        var pending = await inbox.GetPendingAsync(active.Activities[0].Id, token);
        Assert.Equal(active.Activities[0].Title, pending.Title);
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            onboardingInbox.GetPendingAsync(pending.ActivityId, token)
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            drafting.GetAsync(person.Slug, ChecklistPurpose.Offboarding, period.Id, token)
        );
        Assert.Empty(await onboardingInbox.ListAsync(token));
        await Assert.ThrowsAsync<ChecklistNotFoundException>(() =>
            onboardingInbox.ConfirmExternalAsync(active.Activities[0].Id, token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            offboarding.CloseAsync(person.Slug, new(active.Version), token, period.Id)
        );
        await inbox.ConfirmExternalAsync(active.Activities[0].Id, token);
        Assert.Single(await inbox.ListAsync(token));
        Assert.Equal(
            active.Activities[1].Id,
            Assert.Single(await notices.ListCurrentAsync(token)).Key.ActivityId
        );

        if (!cancel)
            await inbox.ConfirmExternalAsync(active.Activities[1].Id, token);

        var ready = (await offboarding.GetAsync(person.Slug, token, period.Id)).Case!;
        var done = cancel
            ? await offboarding.CancelAsync(
                person.Slug,
                new(ready.Version, "Handover moved"),
                token,
                period.Id
            )
            : await offboarding.CloseAsync(person.Slug, new(ready.Version), token, period.Id);
        Assert.Empty(await inbox.ListAsync(token));
        Assert.Empty(await notices.ListCurrentAsync(token));
        Assert.Equal(cancel ? ChecklistState.Cancelled : ChecklistState.Closed, done.Case!.State);
        Assert.Equal(available.MembershipAccess, done.MembershipAccess);
        var departingMember = (await access.ListMembersAsync(token)).Single(item =>
            item.UserId == employee.Id
        );
        Assert.Equal(cutoff, departingMember.SuspensionAt);
        Assert.Contains(done.Case.History, row => row.Action == "offboarding.external-confirmed");
        if (cancel)
            Assert.Contains(done.Case.History, row =>
                row.Action == "offboarding.cancelled" && row.Note == "Handover moved"
            );

        var laterHire = await hiring.RecordAsync(
            new(Guid.NewGuid(), profile, end.AddDays(15)),
            person.Slug,
            token
        );
        var retained = await offboarding.GetAsync(person.Slug, token, period.Id);
        Assert.Equal(done.Case.Id, retained.Case?.Id);
        Assert.Equal(end, retained.Employment?.EndOn);
        Assert.Null((await offboarding.GetAsync(person.Slug, token, laterHire.Id)).Case);
    }
}
