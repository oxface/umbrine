using System.Net;
using System.Net.Http.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task Unit_SettingsChanges_PreserveTenantScopedSnapshotsAndRollbackConcurrentHistory()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var maintainerSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var maintainer = await fixture.Account(maintainerSubject);
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Reporting policy history", Token);
        var otherOrganization = await access.CreateAsync("Other reporting policy history", Token);
        await using var admin = ServicesWithTimeReporting(owner.Id, organization.Id);
        var maintainerEmail = await AdmitReviewerAsync(admin, maintainer.Id);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var person = await LinkPersonAsync(admin, owner.Id, owner.Id, "Reporting person");
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Internal reporting", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Absence"), Token);

        var now = new DateTimeOffset(2026, 9, 30, 9, 0, 0, TimeSpan.Zero);
        var clock = new ReportingTestClock(now);
        var pause = new PauseSettingsSave();
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<TimeProvider>(clock);
                services.AddDbContext<TimeReportingDbContext>(options =>
                    options.AddInterceptors(pause)
                );
            })
        );
        using var ownerClient = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        ownerClient.DefaultRequestHeaders.Add("Test-Subject", ownerSubject);
        using var maintainerClient = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        maintainerClient.DefaultRequestHeaders.Add("Test-Subject", maintainerSubject);
        maintainerClient.DefaultRequestHeaders.Add("Test-Email", maintainerEmail);
        await SetCsrfAsync(ownerClient);
        await SetCsrfAsync(maintainerClient);
        foreach (var userId in new[] { owner.Id, maintainer.Id })
            await ReadAsync<BusinessPermissionGrant>(
                await ownerClient.PutAsJsonAsync(
                    $"/api/organizations/{organization.Slug}/business-grants/{userId}",
                    new ChangeBusinessGrant(TimeReportingPermissions.ManageSettings, true, 0),
                    Token
                )
            );

        var path = $"/api/organizations/{organization.Slug}/time-reporting/settings";
        var firstRequest = new SaveTimeReportingSettings(
            32,
            [new(person.Id, 24)],
            [new(AbsenceReportingCategory.Sickness, project.Id, article.Id)],
            0,
            new(new(DayOfWeek.Friday, new(12, 0)), null)
        );
        var first = await ReadAsync<TimeReportingSettings>(
            await ownerClient.PutAsJsonAsync(path, firstRequest, Token)
        );
        clock.Now = now.AddMinutes(1);
        var secondRequest = firstRequest with
        {
            DefaultWeeklyHours = 36,
            PersonalTargets = [new(person.Id, 20)],
            Mappings = [new(AbsenceReportingCategory.PaidLeave, project.Id, article.Id)],
            ExpectedVersion = first.Version,
            Deadlines = new(new(DayOfWeek.Thursday, new(10, 0)), null),
        };
        var second = await ReadAsync<TimeReportingSettings>(
            await maintainerClient.PutAsJsonAsync(path, secondRequest, Token)
        );

        pause.Arm();
        var losingSave = ownerClient.PutAsJsonAsync(
            path,
            secondRequest with
            {
                DefaultWeeklyHours = 30,
                ExpectedVersion = second.Version,
            },
            Token
        );
        TimeReportingSettings winner;
        try
        {
            await pause.Entered.Task.WaitAsync(TimeSpan.FromSeconds(30), Token);
            clock.Now = now.AddMinutes(2);
            winner = await ReadAsync<TimeReportingSettings>(
                await maintainerClient.PutAsJsonAsync(
                    path,
                    secondRequest with
                    {
                        DefaultWeeklyHours = 28,
                        ExpectedVersion = second.Version,
                    },
                    Token
                )
            );
        }
        finally
        {
            pause.Release.TrySetResult();
        }

        using var losingResponse = await losingSave;
        Assert.Equal(HttpStatusCode.Conflict, losingResponse.StatusCode);
        using var staleResponse = await ownerClient.PutAsJsonAsync(path, firstRequest, Token);
        Assert.Equal(HttpStatusCode.Conflict, staleResponse.StatusCode);
        var current = (
            await ownerClient.GetFromJsonAsync<TimeReportingSettingsWorkspace>(path, Token)
        )!;
        Assert.Equal(winner.Version, current.Settings.Version);
        Assert.Equal(28, current.Settings.DefaultWeeklyHours);

        await using var historyScope = admin.CreateAsyncScope();
        var historyDb = historyScope.ServiceProvider.GetRequiredService<TimeReportingDbContext>();
        var history = await historyDb
            .Set<AuditRecord>()
            .AsNoTracking()
            .OrderBy(row => row.OccurredAt)
            .ToArrayAsync(Token);
        Assert.Equal(3, history.Length);
        Assert.All(history, row =>
        {
            Assert.Equal(organization.Id.ToString("D"), row.TenantKey);
            Assert.Equal("time-reporting.settings.changed", row.Action);
            Assert.Equal("reporting-settings", row.SubjectType);
        });
        Assert.Equal(owner.Id.ToString("D"), history[0].ActorKey);
        Assert.Equal(maintainer.Id.ToString("D"), history[1].ActorKey);
        Assert.Equal(maintainer.Id.ToString("D"), history[2].ActorKey);
        Assert.Equal(now, history[0].OccurredAt);
        Assert.Equal(now.AddMinutes(1), history[1].OccurredAt);
        Assert.Equal(now.AddMinutes(2), history[2].OccurredAt);
        Assert.Equal(
            40,
            history[0].Details.GetProperty("Before").GetProperty("DefaultWeeklyHours").GetDecimal()
        );
        Assert.Equal(
            32,
            history[1].Details.GetProperty("Before").GetProperty("DefaultWeeklyHours").GetDecimal()
        );
        Assert.Equal(
            36,
            history[2].Details.GetProperty("Before").GetProperty("DefaultWeeklyHours").GetDecimal()
        );
        Assert.Equal(
            28,
            history[2].Details.GetProperty("After").GetProperty("DefaultWeeklyHours").GetDecimal()
        );
        var firstSnapshot = history[0].Details.GetProperty("After");
        Assert.Equal(
            24,
            firstSnapshot.GetProperty("PersonalTargets")[0].GetProperty("WeeklyHours").GetDecimal()
        );
        Assert.Equal(
            (int)AbsenceReportingCategory.Sickness,
            firstSnapshot.GetProperty("Mappings")[0].GetProperty("Category").GetInt32()
        );
        Assert.Equal(
            (int)DayOfWeek.Friday,
            firstSnapshot
                .GetProperty("Deadlines")
                .GetProperty("Weekly")
                .GetProperty("Day")
                .GetInt32()
        );

        await using var other = ServicesWithTimeReporting(owner.Id, otherOrganization.Id);
        await using var otherScope = other.CreateAsyncScope();
        var otherDb = otherScope.ServiceProvider.GetRequiredService<TimeReportingDbContext>();
        Assert.Empty(await otherDb.Set<AuditRecord>().AsNoTracking().ToArrayAsync(Token));

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var forbiddenUpdate = new NpgsqlCommand(
            "UPDATE time_reporting.history SET details = '{}'::jsonb WHERE tenant_key = @tenant",
            connection
        );
        forbiddenUpdate.Parameters.AddWithValue("tenant", organization.Id.ToString("D"));
        var denied = await Assert.ThrowsAsync<PostgresException>(() =>
            forbiddenUpdate.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
    }

    private ServiceProvider ServicesWithTimeReporting(Guid user, Guid organization) =>
        fixture.Services(user, organization, configureServices: services =>
            services.AddTimeReportingModule(fixture.ConnectionString)
        );

    private sealed class PauseSettingsSave : SaveChangesInterceptor
    {
        private int armed;
        internal TaskCompletionSource Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal void Arm() => Interlocked.Exchange(ref armed, 1);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default
        )
        {
            if (Interlocked.Exchange(ref armed, 0) == 1)
            {
                Entered.TrySetResult();
                await Release.Task.WaitAsync(cancellationToken);
            }

            return result;
        }
    }
}
