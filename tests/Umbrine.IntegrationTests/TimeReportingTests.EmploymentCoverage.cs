using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task TimeReporting_PartialEmployment_ClosesOnlyEmployedDaysAfterSuspension()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var employeeSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var employee = await fixture.Account(employeeSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Partial employment coverage", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var employeeEmail = await AdmitReviewerAsync(admin, employee.Id);
        var person = await LinkPersonAsync(admin, owner.Id, employee.Id, "Riley Employee");
        using var adminClient = fixture.Client(ownerSubject);
        using var employeeClient = fixture.Client(employeeSubject, employeeEmail);
        await SetCsrfAsync(adminClient);

        var permissions = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.AssignHr,
                OffboardingPermissions.Manage,
                ProjectPermissions.ManageCatalogue,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        await admin
            .GetRequiredService<IPeople>()
            .ChangeResponsibleHrAsync(person.Slug, new(owner.Id, true, person.Version), Token);
        var start = new DateOnly(2026, 10, 14);
        var rejoin = new DateOnly(2026, 10, 26);
        var last = rejoin.AddDays(1);
        var hiring = admin.GetRequiredService<IConfirmedHireEmployment>();
        var employment = admin.GetRequiredService<IPersonEmployment>();
        foreach (var (startOn, endOn) in new[] { (start, start.AddDays(2)), (rejoin, last) })
        {
            var period = await hiring.RecordAsync(
                new(Guid.NewGuid(), new("Riley Employee", null), startOn),
                person.Slug,
                Token
            );
            await employment.RecordEndAsync(
                person.Slug,
                period.Id,
                new(endOn, DepartureReason.Resignation, null),
                Token
            );
        }

        var api = $"/api/organizations/{organization.Slug}";
        var reporting = api + "/time-reporting";
        foreach (
            var permission in new[]
            {
                TimeReportingPermissions.ViewCoverage,
                TimeReportingPermissions.CloseMonths,
                TimeReportingPermissions.ManageSettings,
            }
        )
            await ReadAsync<BusinessPermissionGrant>(
                await adminClient.PutAsJsonAsync(
                    $"{api}/business-grants/{owner.Id}",
                    new ChangeBusinessGrant(permission, true, 0),
                    Token
                )
            );

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Internal time", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Sickness"), Token);
        await ReadAsync<TimeReportingSettings>(
            await adminClient.PutAsJsonAsync(
                reporting + "/settings",
                new SaveTimeReportingSettings(
                    40,
                    [],
                    [new(AbsenceReportingCategory.Sickness, project.Id, article.Id)],
                    0
                ),
                Token
            )
        );

        await using var employeeScope = fixture.Services(employee.Id, organization.Id);
        await employeeScope
            .GetRequiredService<IPersonnelAbsences>()
            .ReportSicknessAsync(
                person.Slug,
                new(new(new(2026, 10, 1), new(2026, 10, 31), null), true),
                Token
            );
        var ownMonth = await ReadAsync<OwnReportingCoverage>(
            await employeeClient.GetAsync(
                reporting + "/coverage/my?period=Month&date=2026-10-01",
                Token
            )
        );
        Assert.Equal(40, ownMonth.Coverage.ExpectedHours);
        Assert.Equal(40, ownMonth.Coverage.AcceptedAbsenceHours);
        var gap = await ReadAsync<OwnReportingCoverage>(
            await employeeClient.GetAsync(
                reporting + "/coverage/my?period=Week&date=2026-10-19",
                Token
            )
        );
        Assert.Equal(0, gap.Coverage.ExpectedHours);

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(
            await access.ListMembersAsync(Token),
            row => row.UserId == employee.Id
        );
        await access.SuspendMembershipAsync(employee.Id, member.Version, Token);
        using var denied = await employeeClient.GetAsync(
            reporting + "/coverage/my?period=Month&date=2026-10-01",
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var coverage = await ReadAsync<OrganizationReportingCoverage>(
            await adminClient.GetAsync(
                reporting + "/coverage/people?period=Month&date=2026-10-01",
                Token
            )
        );
        Assert.Equal(
            40,
            Assert
                .Single(coverage.People.Items, row => row.PersonId == person.Id)
                .Coverage.ExpectedHours
        );
        var closure = await ReadAsync<ReportingMonthClosing>(
            await adminClient.PostAsJsonAsync(
                $"{reporting}/coverage/people/{person.Id:D}/months/2026-10-01/close",
                new CloseReportingMonth(false),
                Token
            )
        );
        Assert.Equal(owner.Id, closure.ClosedByUserId);
    }
}
