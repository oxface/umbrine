using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonEmploymentEndTests(FoundationFixture fixture)
{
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

        var person = await people.GetAsync(slug, cancellationToken);
        var linked = await people.LinkAccountAsync(
            slug,
            new(owner.Id, person.Version),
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
            owner.Id,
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
        var audit = Assert.Single(
            await people.HistoryAsync(slug, cancellationToken),
            entry => entry.Action == "employment.end-recorded"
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
