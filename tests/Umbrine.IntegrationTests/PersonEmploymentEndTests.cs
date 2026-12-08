using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonEmploymentEndTests(FoundationFixture fixture)
{
    [Fact]
    public async Task Unit_ActiveOffboarding_SuspendedAssigneeCanBeReplacedAndCaseClosed()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Checklist recovery", token);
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
            }
        )
            await permissions.ChangeAsync(owner.Id, new(key, true, 0), token);

        var replacementSubject = Guid.NewGuid().ToString();
        var nextAssignee = await fixture.Account(replacementSubject);
        await AdmitAsync(nextAssignee.Id);
        await permissions.ChangeAsync(
            nextAssignee.Id,
            new(OffboardingPermissions.Manage, true, 0),
            token
        );
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        await AdmitAsync(employee.Id);

        async Task AdmitAsync(Guid userId)
        {
            var email = $"{userId:N}@example.test";
            var invitation = await scope
                .GetRequiredService<IOrganizationInvitations>()
                .CreateAsync(email, token);
            await using var recipient = fixture.Services(userId, null, email);
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, token);
        }

        var employment = await scope
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(
                new(Guid.NewGuid(), new("Demo employee", null), new(2025, 1, 1)),
                null,
                token
            );
        var slug = employment.PersonSlug;
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(slug, token);
        var linked = await people.LinkAccountAsync(slug, new(employee.Id, person.Version), token);
        await people.ChangeResponsibleHrAsync(slug, new(owner.Id, true, linked.Version), token);
        await scope
            .GetRequiredService<IPersonEmployment>()
            .RecordEndAsync(
                slug,
                employment.Id,
                new(new(2026, 1, 1), DepartureReason.Resignation, null),
                token
            );
        var checklists = scope.GetRequiredService<IOffboarding>();
        var preset = await checklists.CreatePresetAsync(
            new("Exit tasks", [new("Return equipment", 0, ChecklistActivityKind.External)], 0),
            token
        );
        var draft = await checklists.CreateDraftAsync(
            slug,
            new(employment.Id, preset.Id, preset.Version),
            token,
            employment.Id
        );
        var draftActivity = Assert.Single(draft.Case!.Activities);
        var assigned = await checklists.ReviseDraftAsync(
            slug,
            new(
                draft.Case.Version,
                [
                    new(
                        draftActivity.Id,
                        draftActivity.Title,
                        draftActivity.Kind,
                        employee.Id,
                        draftActivity.DueOn
                    ),
                ]
            ),
            token,
            employment.Id
        );
        var active = await checklists.StartAsync(
            slug,
            new(assigned.Case!.Version),
            token,
            employment.Id
        );
        var members = scope.GetRequiredService<IOrganizationAccess>();
        var membership = Assert.Single(await members.ListMembersAsync(token), row =>
            row.UserId == employee.Id
        );
        await members.SuspendMembershipAsync(employee.Id, membership.Version, token);

        using var client = fixture.Client(subject);
        var endpoint =
            $"/api/organizations/{organization.Slug}/personnel/people/{slug}/employment/{employment.Id}/offboarding/activities/reassign";
        var assignOwner = new ReassignChecklistActivity(
            draftActivity.Id,
            owner.Id,
            active.Case!.Version
        );
        using var withoutToken = await client.PostAsJsonAsync(endpoint, assignOwner, token);
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);

        using var nonCoordinator = fixture.Client(replacementSubject);
        var otherSession = await nonCoordinator.GetFromJsonAsync<Session>("/api/session", token);
        nonCoordinator.DefaultRequestHeaders.Add("X-CSRF-TOKEN", otherSession!.CsrfToken);
        using var unassigned = await nonCoordinator.PostAsJsonAsync(endpoint, assignOwner, token);
        Assert.Equal(HttpStatusCode.Forbidden, unassigned.StatusCode);

        var session = await client.GetFromJsonAsync<Session>("/api/session", token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        using var response = await client.PostAsJsonAsync(endpoint, assignOwner, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = (await response.Content.ReadFromJsonAsync<ChecklistWorkspace>(token))!;
        var activity = Assert.Single(updated.Case!.Activities);
        Assert.Equal(owner.Id, activity.AssigneeId);
        Assert.Equal(draftActivity.DueOn, activity.DueOn);
        var entry = Assert.Single(updated.Case.History, row =>
            row.Action == "offboarding.activity-reassigned"
        );
        Assert.Equal(owner.Id.ToString("D"), entry.ActorId);
        Assert.Equal(active.Case.Version + 1, updated.Case.Version);
        Assert.True(entry.OccurredAt >= active.Case.History.Max(row => row.OccurredAt));
        Assert.Equal(employee.Id, Assert.Single(entry.ActivitiesBefore!).AssigneeId);
        Assert.Equal(owner.Id, Assert.Single(entry.ActivitiesAfter!).AssigneeId);

        using var unavailable = await client.PostAsJsonAsync(
            endpoint,
            new ReassignChecklistActivity(activity.Id, employee.Id, updated.Case.Version),
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unavailable.StatusCode);
        using var stale = await client.PostAsJsonAsync(
            endpoint,
            new ReassignChecklistActivity(activity.Id, nextAssignee.Id, active.Case!.Version),
            token
        );
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        using var valid = await client.PostAsJsonAsync(
            endpoint,
            new ReassignChecklistActivity(activity.Id, nextAssignee.Id, updated.Case.Version),
            token
        );
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        var reassigned = (await valid.Content.ReadFromJsonAsync<ChecklistWorkspace>(token))!.Case!;
        Assert.Equal(updated.Case.Version + 1, reassigned.Version);
        Assert.Equal(nextAssignee.Id, Assert.Single(reassigned.Activities).AssigneeId);
        var nextEntry = Assert.Single(reassigned.History, row =>
            row.Action == "offboarding.activity-reassigned" && row.Id != entry.Id
        );
        Assert.Equal(owner.Id.ToString("D"), nextEntry.ActorId);
        Assert.Equal(owner.Id, Assert.Single(nextEntry.ActivitiesBefore!).AssigneeId);
        Assert.Equal(nextAssignee.Id, Assert.Single(nextEntry.ActivitiesAfter!).AssigneeId);

        await using var replacement = fixture.Services(nextAssignee.Id, organization.Id);
        var inbox = replacement.GetRequiredService<IOffboardingInbox>();
        Assert.Equal(activity.Id, Assert.Single(await inbox.ListAsync(token)).ActivityId);
        await inbox.ConfirmExternalAsync(activity.Id, token);
        await using var closeScope = fixture.Services(owner.Id, organization.Id);
        var coordinator = closeScope.GetRequiredService<IOffboarding>();
        var ready = await coordinator.GetAsync(slug, token, employment.Id);
        var closed = await coordinator.CloseAsync(
            slug,
            new(ready.Case!.Version),
            token,
            employment.Id
        );
        Assert.Equal(ChecklistState.Closed, closed.Case!.State);
    }

    private sealed record Session(string CsrfToken);

    [Fact]
    public async Task ExistingEmployment_ImportedProfile_RetainsOneVerifiedPeriodWithScopedDeparture()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Existing employment", token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var key in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OnboardingPermissions.Manage,
                OffboardingPermissions.Manage,
                OffboardingPermissions.MaintainPresets,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(key, true, 0), token);

        var import = scope.GetRequiredService<IPersonnelBaselineImport>();
        const string csv = "person_source_key_v1,display_name,contact_email\nhr-1,Riley Morgan,\n";
        var preview = await import.PreviewAsync(new(csv), token);
        Assert.NotNull(preview.Revision);
        await import.ApplyAsync(new(csv, preview.Revision), token);
        var people = scope.GetRequiredService<IPeople>();
        var person = Assert.Single(await people.ListAsync(token));
        var slug = person.Slug;
        var employment = scope.GetRequiredService<IPersonEmployment>();
        var request = new RecordExistingEmployment(
            Guid.NewGuid(),
            new(2024, 1, 15),
            ExistingEmploymentSource.PreviousHrSystem
        );
        Assert.True((await employment.GetAsync(slug, token)).CanRecordExisting);
        var draft = await people.CreateAsync(new("Unapplied profile", null), token);
        Assert.False((await employment.GetAsync(draft.Slug, token)).CanRecordExisting);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.RecordExistingAsync(draft.Slug, request, token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.RecordExistingAsync(slug, request with { StartOn = new(2099, 1, 1) }, token)
        );

        await using var retryScope = fixture.Services(owner.Id, organization.Id);
        var retry = retryScope.GetRequiredService<IPersonEmployment>();
        var saved = await Task.WhenAll(
            employment.RecordExistingAsync(slug, request, token),
            retry.RecordExistingAsync(slug, request, token)
        );
        Assert.All(saved, workspace =>
        {
            Assert.False(workspace.CanRecordExisting);
            Assert.False(workspace.CanRecordEnd);
            Assert.Equal(
                new PersonEmploymentPeriod(
                    request.RecordId,
                    request.StartOn,
                    null,
                    ExistingSource: request.Source
                ),
                Assert.Single(workspace.Periods)
            );
        });
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.RecordExistingAsync(
                slug,
                request with
                {
                    Source = ExistingEmploymentSource.EmploymentAgreement,
                },
                token
            )
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.RecordExistingAsync(slug, request with { RecordId = Guid.NewGuid() }, token)
        );
        var audit = Assert.Single(await people.HistoryAsync(slug, token), entry =>
            entry.Action == "employment.existing-recorded"
        );
        Assert.Equal(owner.Id.ToString("D"), audit.ActorId);
        Assert.Equal(
            new ExistingEmploymentRecordedV1(request.RecordId, request.StartOn, request.Source),
            Assert.IsType<ExistingEmploymentRecordedV1>(audit.Details)
        );
        var confirmed = scope.GetRequiredService<IConfirmedHireEmployment>();
        Assert.Null(await confirmed.FindAsync(request.RecordId, token));
        Assert.Empty(await confirmed.FindRecordedSourceIdsAsync([request.RecordId], token));
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            confirmed.RecordAsync(
                new(Guid.NewGuid(), new("Riley Morgan", null), request.StartOn),
                slug,
                token
            )
        );

        var departure = new RecordEmploymentEnd(
            new(2025, 1, 15),
            DepartureReason.Resignation,
            null
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            employment.RecordEndAsync(slug, request.RecordId, departure, token)
        );
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await scope
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, token);
        await using var recipient = fixture.Services(employee.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, token);
        foreach (
            var key in new[]
            {
                PersonnelPermissions.View,
                OnboardingPermissions.Manage,
                OffboardingPermissions.Manage,
            }
        )
            await permissions.ChangeAsync(employee.Id, new(key, true, 0), token);

        var detail = await people.GetAsync(slug, token);
        var linked = await people.LinkAccountAsync(slug, new(employee.Id, detail.Version), token);
        var selfAssigned = await people.ChangeResponsibleHrAsync(
            slug,
            new(employee.Id, true, linked.Version),
            token
        );
        await people.ChangeResponsibleHrAsync(
            slug,
            new(owner.Id, true, selfAssigned.Version),
            token
        );
        await using var self = fixture.Services(employee.Id, organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            self.GetRequiredService<IPersonEmployment>()
                .RecordEndAsync(slug, request.RecordId, departure, token)
        );
        var onboarding = scope.GetRequiredService<IOnboarding>();
        Assert.Null((await onboarding.GetAsync(slug, token, request.RecordId)).Employment);
        var ended = await employment.RecordEndAsync(slug, request.RecordId, departure, token);
        Assert.Equal(departure.EndOn, Assert.Single(ended.Periods).EndOn);
        Assert.Equal(
            departure.EndOn,
            Assert.Single((await retry.RecordExistingAsync(slug, request, token)).Periods).EndOn
        );
        var offboarding = scope.GetRequiredService<IOffboarding>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            self.GetRequiredService<IOnboarding>().GetAsync(slug, token, request.RecordId)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            self.GetRequiredService<IOffboarding>().GetAsync(slug, token, request.RecordId)
        );
        var preset = await offboarding.CreatePresetAsync(
            new("Handover", [new("Return equipment", 0, ChecklistActivityKind.External)], 0),
            token
        );
        var prepared = await offboarding.CreateDraftAsync(
            slug,
            new(request.RecordId, preset.Id, preset.Version),
            token,
            request.RecordId
        );
        var activity = Assert.Single(prepared.Case!.Activities);
        var assigned = await offboarding.ReviseDraftAsync(
            slug,
            new(
                prepared.Case.Version,
                [new(activity.Id, activity.Title, activity.Kind, employee.Id, activity.DueOn)]
            ),
            token,
            request.RecordId
        );
        await offboarding.StartAsync(slug, new(assigned.Case!.Version), token, request.RecordId);
        var inbox = self.GetRequiredService<IOffboardingInbox>();
        Assert.Equal(activity.Id, Assert.Single(await inbox.ListAsync(token)).ActivityId);
        await inbox.ConfirmExternalAsync(activity.Id, token);
        await using var reopened = fixture.Services(owner.Id, organization.Id);
        var coordinator = reopened.GetRequiredService<IOffboarding>();
        var completed = await coordinator.GetAsync(slug, token, request.RecordId);
        var closed = await coordinator.CloseAsync(
            slug,
            new(completed.Case!.Version),
            token,
            request.RecordId
        );
        Assert.Equal(ChecklistState.Closed, closed.Case!.State);
        Assert.True(closed.MembershipAccess?.IsActive);
        Assert.Null(closed.MembershipAccess?.SuspensionAt);

        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.RecordExistingAsync(
                slug,
                request with
                {
                    RecordId = Guid.NewGuid(),
                    StartOn = departure.EndOn,
                },
                token
            )
        );
        var current = request with
        {
            RecordId = Guid.NewGuid(),
            StartOn = departure.EndOn.AddDays(1),
        };
        await employment.RecordExistingAsync(slug, current, token);
        var scheduled = await employment.RecordEndAsync(
            slug,
            current.RecordId,
            departure with
            {
                EndOn = new DateOnly(2099, 1, 1),
            },
            token
        );
        Assert.False(scheduled.CanRecordExisting);

        var other = await access.CreateAsync("Other existing employment", token);
        await using var otherScope = fixture.Services(owner.Id, other.Id);
        var otherEmployment = otherScope.GetRequiredService<IPersonEmployment>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            otherEmployment.RecordExistingAsync(slug, request, token)
        );
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), token);
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            otherEmployment.RecordExistingAsync(slug, request, token)
        );
    }

    [Fact]
    public async Task EmploymentEnd_AssignedHrRecordsDeparture_PreservesHistoryAndAllowsLaterEmployment()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Departure review", cancellationToken);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var key in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OffboardingPermissions.Manage,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(key, true, 0), cancellationToken);

        var hiring = scope.GetRequiredService<IConfirmedHireEmployment>();
        var people = scope.GetRequiredService<IPeople>();
        var employment = scope.GetRequiredService<IPersonEmployment>();
        var start = new DateOnly(2025, 1, 13);
        var end = new DateOnly(2025, 7, 11);
        var profile = new PersonProfile("Riley Morgan", null);
        var original = await hiring.RecordAsync(
            new(Guid.NewGuid(), profile, start),
            null,
            cancellationToken
        );
        var slug = original.PersonSlug;
        var departure = new RecordEmploymentEnd(
            end,
            DepartureReason.Resignation,
            "Notice received in writing"
        );
        Assert.False((await employment.GetAsync(slug, cancellationToken)).CanRecordEnd);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            employment.RecordEndAsync(slug, original.Id, departure, cancellationToken)
        );

        var employee = await fixture.Account(Guid.NewGuid().ToString());
        var employeeEmail = $"{employee.Id:N}@example.test";
        var employeeInvitation = await scope
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(employeeEmail, cancellationToken);
        await using var employeeRecipient = fixture.Services(employee.Id, null, employeeEmail);
        await employeeRecipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(employeeInvitation.Token, cancellationToken);
        var person = await people.GetAsync(slug, cancellationToken);
        var linked = await people.LinkAccountAsync(
            slug,
            new(employee.Id, person.Version),
            cancellationToken
        );
        await people.ChangeResponsibleHrAsync(
            slug,
            new(owner.Id, true, linked.Version),
            cancellationToken
        );

        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.RecordEndAsync(
                slug,
                original.Id,
                departure with
                {
                    EndOn = start.AddDays(-1),
                },
                cancellationToken
            )
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.RecordEndAsync(
                slug,
                original.Id,
                departure with
                {
                    DepartureReason = (DepartureReason)999,
                },
                cancellationToken
            )
        );
        var recorded = await employment.RecordEndAsync(
            slug,
            original.Id,
            departure,
            cancellationToken
        );
        Assert.Equal(
            new PersonEmploymentPeriod(original.Id, start, end, DepartureReason.Resignation),
            Assert.Single(recorded.Periods)
        );
        Assert.Equal(
            employee.Id,
            (await people.GetAsync(slug, cancellationToken)).LinkedAccount?.UserId
        );

        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.RecordEndAsync(slug, original.Id, departure, cancellationToken)
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            hiring.RecordAsync(new(Guid.NewGuid(), profile, end), slug, cancellationToken)
        );

        var rehire = await hiring.RecordAsync(
            new(Guid.NewGuid(), profile, end.AddDays(3)),
            slug,
            cancellationToken
        );
        var periods = (await employment.GetAsync(slug, cancellationToken)).Periods;
        Assert.Equal(2, periods.Count);
        Assert.Equal(rehire.Id, periods[0].Id);
        Assert.Null(periods[0].EndOn);
        Assert.Equal(end, periods[1].EndOn);
        var audit = Assert.Single(await people.HistoryAsync(slug, cancellationToken), entry =>
            entry.Action == "employment.end-recorded"
        );
        Assert.Equal(owner.Id.ToString("D"), audit.ActorId);
        Assert.Equal(
            new EmploymentEndRecordedV1(
                original.Id,
                end,
                departure.Note,
                DepartureReason.Resignation
            ),
            Assert.IsType<EmploymentEndRecordedV1>(audit.Details)
        );

        var reader = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await scope
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, cancellationToken);
        await using var recipient = fixture.Services(reader.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, cancellationToken);
        await permissions.ChangeAsync(
            reader.Id,
            new(PersonnelPermissions.View, true, 0),
            cancellationToken
        );
        await permissions.ChangeAsync(
            reader.Id,
            new(OffboardingPermissions.Manage, true, 0),
            cancellationToken
        );

        await using var viewer = fixture.Services(reader.Id, organization.Id);
        var visible = await viewer
            .GetRequiredService<IPersonEmployment>()
            .GetAsync(slug, cancellationToken);
        Assert.False(visible.CanRecordEnd);
        Assert.Equal(end, visible.Periods[1].EndOn);
        Assert.Null(visible.Periods[1].DepartureReason);
        var visibleAudit = Assert.Single(
            await viewer.GetRequiredService<IPeople>().HistoryAsync(slug, cancellationToken),
            entry => entry.Action == "employment.end-recorded"
        );
        Assert.Equal(
            new EmploymentEndRecordedV1(original.Id, end, null),
            Assert.IsType<EmploymentEndRecordedV1>(visibleAudit.Details)
        );
    }
}
