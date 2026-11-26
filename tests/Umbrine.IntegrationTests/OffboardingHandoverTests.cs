using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OffboardingHandoverTests(FoundationFixture fixture)
{
    [Fact]
    public async Task OffboardingHandover_SuspendedMemberAndLiveReassignment_ExposesOnlyCurrentResponsibilitiesToAssignedHr()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Handover studio", token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var departing = await AdmitAsync("departing@example.test");
        var hr = await AdmitAsync("coordinator@example.test");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OffboardingPermissions.Manage,
                GrowthPermissions.CoordinateMentoring,
                ProjectPermissions.ManageCatalogue,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), token);

        await grants.ChangeAsync(hr.Id, new(OffboardingPermissions.Manage, true, 0), token);
        await grants.ChangeAsync(hr.Id, new(PersonnelPermissions.View, true, 0), token);
        var people = admin.GetRequiredService<IPeople>();
        var period = await admin
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(new(Guid.NewGuid(), new("Riley", null), new(2025, 1, 1)), null, token);
        var person = await people.GetAsync(period.PersonSlug, token);
        person = await people.LinkAccountAsync(
            person.Slug,
            new(departing.Id, person.Version),
            token
        );
        await people.ChangeResponsibleHrAsync(person.Slug, new(hr.Id, true, person.Version), token);
        var mentee = await AddPersonAsync("Mentee");
        var readerSubject = await AddPersonAsync("Reader-only colleague");
        var replacement = await AddPersonAsync("Replacement");
        await people.LinkAccountAsync(replacement.Slug, new(owner.Id, replacement.Version), token);

        var mentoring = admin.GetRequiredService<IMentoringAssignments>();
        var assignedMentor = await mentoring.ChangeAsync(
            mentee.Slug,
            new(departing.Id, RoadmapParticipantKind.Mentor, true, 0),
            token
        );
        await mentoring.ChangeAsync(
            readerSubject.Slug,
            new(departing.Id, RoadmapParticipantKind.Reader, true, 0),
            token
        );

        var projects = admin.GetRequiredService<IProjectCatalogue>();
        var primary = await projects.CreateProjectAsync(new("Atlas", null), token);
        var substitute = await projects.CreateProjectAsync(new("Beacon", null), token);
        await projects.ConfigureTimeReportReviewerAsync(primary.Id, new(person.Id, null), token);
        await projects.ConfigureTimeReportReviewerAsync(
            substitute.Id,
            new(replacement.Id, null, person.Id),
            token
        );
        await using var hrScope = fixture.Services(hr.Id, organization.Id);
        await hrScope
            .GetRequiredService<IPersonEmployment>()
            .RecordEndAsync(
                person.Slug,
                period.Id,
                new(new(2025, 7, 1), DepartureReason.Resignation, null),
                token
            );

        var offboarding = hrScope.GetRequiredService<IOffboarding>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            admin.GetRequiredService<IOffboarding>().GetAsync(person.Slug, token, period.Id)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            hrScope.GetRequiredService<IMentoringAssignments>().GetAsync(mentee.Slug, token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            hrScope
                .GetRequiredService<IProjectCatalogue>()
                .GetTimeReportReviewerAsync(primary.Id, token)
        );

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var membership = Assert.Single(
            await access.ListMembersAsync(token),
            entry => entry.UserId == departing.Id
        );
        await access.SuspendMembershipAsync(departing.Id, membership.Version, token);

        var workspace = await offboarding.GetAsync(person.Slug, token, period.Id);
        Assert.False(workspace.MembershipAccess?.IsActive);
        var handover = Assert.IsType<OffboardingHandover>(workspace.Handover);
        Assert.Equal(new OffboardingMentee(mentee.Id, "Mentee"), Assert.Single(handover.Mentees));
        Assert.Equal(
            [
                new(primary.Id, "Atlas", OffboardingReviewerRole.Primary),
                new(substitute.Id, "Beacon", OffboardingReviewerRole.Substitute),
            ],
            handover.ProjectReviews
        );

        var replaced = await mentoring.ChangeAsync(
            mentee.Slug,
            new(owner.Id, RoadmapParticipantKind.Mentor, true, assignedMentor.Version),
            token
        );
        await mentoring.ChangeAsync(
            mentee.Slug,
            new(departing.Id, RoadmapParticipantKind.Mentor, false, replaced.Version),
            token
        );
        await projects.ConfigureTimeReportReviewerAsync(
            primary.Id,
            new(replacement.Id, person.Id),
            token
        );
        await projects.ConfigureTimeReportReviewerAsync(
            substitute.Id,
            new(replacement.Id, replacement.Id, null, person.Id),
            token
        );
        var updated = Assert.IsType<OffboardingHandover>(
            (await offboarding.GetAsync(person.Slug, token, period.Id)).Handover
        );
        Assert.Empty(updated.Mentees);
        Assert.Empty(updated.ProjectReviews);

        async Task<ApplicationUser> AdmitAsync(string email)
        {
            var account = await fixture.Account(Guid.NewGuid().ToString());
            var invitation = await invitations.CreateAsync(email, token);
            await using var recipient = fixture.Services(account.Id, null, email);
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, token);
            return account;
        }

        async Task<PersonDetail> AddPersonAsync(string name)
        {
            var draft = await people.CreateAsync(new(name, null), token);
            return await people.ApplyAsync(draft.Slug, draft.Version, token);
        }
    }
}
