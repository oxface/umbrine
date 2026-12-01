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
    public async Task LocationHolidays_DatedTransfer_ChangesPersonalCoverageAndKeepsSharedDeadline()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var moverSubject = Guid.NewGuid().ToString();
        var colleagueSubject = Guid.NewGuid().ToString();
        var owner = (await fixture.Account(ownerSubject)).Id;
        var mover = (await fixture.Account(moverSubject)).Id;
        var colleague = (await fixture.Account(colleagueSubject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Location holidays", Token);
        await using var admin = fixture.Services(owner, organization.Id);
        var moverEmail = await AdmitReviewerAsync(admin, mover);
        var colleagueEmail = await AdmitReviewerAsync(admin, colleague);
        await using var moverScope = fixture.Services(mover, organization.Id);
        await using var colleagueScope = fixture.Services(colleague, organization.Id);
        using var ownerClient = fixture.Client(ownerSubject);
        using var moverClient = fixture.Client(moverSubject, moverEmail);
        using var colleagueClient = fixture.Client(colleagueSubject, colleagueEmail);
        await SetCsrfAsync(ownerClient);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                OrganizationStructurePermissions.Manage,
                PersonnelPermissions.ManageAffiliations,
                ProjectPermissions.ManageCatalogue,
            }
        )
            await grants.ChangeAsync(owner, new(permission, true, 0), Token);

        var structure = admin.GetRequiredService<IOrganizationStructure>();
        var first = await structure.CreateAsync(
            new(StructureDefinitionKind.Location, "Porto", null, 0),
            Token
        );
        var definitions = await structure.CreateAsync(
            new(StructureDefinitionKind.Location, "Helsinki", null, first.Version),
            Token
        );
        var porto = definitions.Definitions.Single(location => location.Name == "Porto").Id;
        var helsinki = definitions.Definitions.Single(location => location.Name == "Helsinki").Id;
        var moverPerson = await LinkPersonAsync(admin, owner, mover, "Riley");
        var colleaguePerson = await LinkPersonAsync(admin, owner, colleague, "Morgan");
        var monday = new DateOnly(2030, 6, 10);
        var thursday = monday.AddDays(3);
        var friday = monday.AddDays(4);
        var affiliations = admin.GetRequiredService<IPersonAffiliations>();
        var original = await affiliations.RecordAsync(
            moverPerson.Slug,
            new(porto, monday.AddDays(-10), null, 0),
            Token
        );
        await affiliations.RecordAsync(
            moverPerson.Slug,
            new(helsinki, thursday, null, original.Version),
            Token
        );
        await affiliations.RecordAsync(
            colleaguePerson.Slug,
            new(helsinki, monday.AddDays(-10), null, 0),
            Token
        );

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var initial = await access.GetWorkingCalendarAsync(Token);
        var save = new SaveWorkingCalendar(
            "Europe/Kyiv",
            initial.WorkingDays.ToArray(),
            [new(thursday, "Shared holiday", null)],
            initial.Version,
            [
                new(monday.AddDays(-1), "Porto holiday", monday, porto),
                new(friday, "Helsinki holiday", null, helsinki),
            ]
        );
        var badLocation = await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.SaveWorkingCalendarAsync(
                save with
                {
                    LocationHolidays = [new(monday, "Unknown location", null, Guid.NewGuid())],
                },
                Token
            )
        );
        Assert.Equal("organization.working-calendar.holiday-location-invalid", badLocation.Code);
        var configured = await access.SaveWorkingCalendarAsync(save, Token);
        Assert.Equal(2, configured.LocationHolidays?.Count);
        Assert.Equal(
            thursday,
            Assert.Single((await access.GetWorkingCalendarAsync(Token)).Holidays).Date
        );
        Assert.Equal(
            configured.LocationHolidays,
            (
                await access.SaveWorkingCalendarAsync(
                    save with
                    {
                        ExpectedVersion = configured.Version,
                        LocationHolidays = null,
                    },
                    Token
                )
            ).LocationHolidays
        );

        var deadline = new WeeklyReportingDeadline(
            DayOfWeek.Friday,
            new(16, 0),
            Rollover: ReportingDeadlineRollover.PreviousWorkingDay
        );
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Internal work", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Sickness"), Token);
        var organizationPath = $"/api/organizations/{organization.Slug}";
        await ReadAsync<BusinessPermissionGrant>(
            await ownerClient.PutAsJsonAsync(
                $"{organizationPath}/business-grants/{owner}",
                new ChangeBusinessGrant(TimeReportingPermissions.ManageSettings, true, 0),
                Token
            )
        );
        await ReadAsync<TimeReportingSettings>(
            await ownerClient.PutAsJsonAsync(
                $"{organizationPath}/time-reporting/settings",
                new SaveTimeReportingSettings(
                    40,
                    [],
                    [new(AbsenceReportingCategory.Sickness, project.Id, article.Id)],
                    0,
                    new(deadline, null)
                ),
                Token
            )
        );
        var moverCalendar = moverScope.GetRequiredService<IPersonnelAbsences>();
        var colleagueCalendar = colleagueScope.GetRequiredService<IPersonnelAbsences>();
        var personal = await moverCalendar.GetAvailabilityCalendarAsync(null, Token);
        Assert.Contains(new(monday, "Porto holiday", monday.AddDays(-1)), personal.Holidays);
        Assert.Contains(new(thursday, "Shared holiday", null), personal.Holidays);
        Assert.Contains(new(friday, "Helsinki holiday", null), personal.Holidays);
        var other = await colleagueCalendar.GetAvailabilityCalendarAsync(null, Token);
        Assert.Equal([thursday, friday], other.Holidays.Select(holiday => holiday.Date));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            moverCalendar.GetAvailabilityCalendarAsync(colleaguePerson.Id, Token)
        );
        await grants.ChangeAsync(mover, new(AbsencePermissions.ViewAvailability, true, 0), Token);
        await using var refreshed = fixture.Services(mover, organization.Id);
        var coworker = await refreshed
            .GetRequiredService<IPersonnelAbsences>()
            .GetAvailabilityCalendarAsync(colleaguePerson.Id, Token);
        Assert.Equal(other.Holidays, coworker.Holidays);
        await refreshed
            .GetRequiredService<IPersonnelAbsences>()
            .ReportSicknessAsync(moverPerson.Slug, new(new(monday, friday, null), true), Token);

        var coveragePath =
            $"{organizationPath}/time-reporting/coverage/my?period=Week&date={monday:yyyy-MM-dd}";
        var moverCoverage = await ReadAsync<OwnReportingCoverage>(
            await moverClient.GetAsync(coveragePath, Token)
        );
        var colleagueCoverage = await ReadAsync<OwnReportingCoverage>(
            await colleagueClient.GetAsync(coveragePath, Token)
        );
        Assert.Equal(16, moverCoverage.Coverage.ExpectedHours);
        Assert.Equal(16, moverCoverage.Coverage.AcceptedAbsenceHours);
        Assert.Equal(24, colleagueCoverage.Coverage.ExpectedHours);
        Assert.Equal(moverCoverage.Deadline, colleagueCoverage.Deadline);
        Assert.Equal(
            new DateTimeOffset(2030, 6, 14, 13, 0, 0, TimeSpan.Zero),
            moverCoverage.Deadline?.DueAt
        );
        Assert.Equal("Europe/Kyiv", moverCoverage.Deadline?.TimeZoneId);

        foreach (
            var permission in new[]
            {
                PersonnelPermissions.AssignHr,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
            }
        )
            await grants.ChangeAsync(owner, new(permission, true, 0), Token);

        var hire = await admin
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(
                new(Guid.NewGuid(), new("Riley", null), monday.AddDays(1)),
                moverPerson.Slug,
                Token
            );
        var people = admin.GetRequiredService<IPeople>();
        var profile = await people.GetAsync(moverPerson.Slug, Token);
        await people.ChangeResponsibleHrAsync(
            moverPerson.Slug,
            new(owner, true, profile.Version),
            Token
        );
        var onboarding = admin.GetRequiredService<IOnboarding>();
        var preset = await onboarding.CreatePresetAsync(
            new(
                "Office orientation",
                [new("Send first-day details", -1, ChecklistActivityKind.External)],
                0
            ),
            Token
        );
        var checklist = await onboarding.CreateDraftAsync(
            moverPerson.Slug,
            new(hire.Id, preset.Id, preset.Version),
            Token
        );
        Assert.Equal(monday.AddDays(-3), Assert.Single(checklist.Case!.Activities).DueOn);
    }
}
