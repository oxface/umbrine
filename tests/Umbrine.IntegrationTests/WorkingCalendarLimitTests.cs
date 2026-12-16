using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbrine.Access;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class WorkingCalendarLimitTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly DateOnly SharedStart = new(2020, 1, 1);
    private static readonly DateOnly LocationStart = new(2021, 1, 1);

    [Fact]
    public async Task WorkingCalendar_DefaultBudgetFilledExactly_SavesSharedAndLocationHolidays()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var admin = fixture.Services(owner, organization.Id);
        var locations = await LocationsAsync(admin, owner, 9);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var initial = await access.GetWorkingCalendarConfigurationAsync(Token);

        var saved = await access.SaveWorkingCalendarAsync(
            new(
                initial.TimeZoneId,
                initial.WorkingDays.ToArray(),
                Holidays(SharedStart, 400, "Shared"),
                initial.Version,
                [
                    .. locations.SelectMany(
                        (location, index) =>
                            Holidays(LocationStart, 400, $"Location {index}", location)
                    ),
                ]
            ),
            Token
        );

        Assert.Equal(initial.Version + 1, saved.Version);
        Assert.Equal(400, saved.Holidays.Count);
        Assert.Equal(3600, saved.LocationHolidays?.Count);
        var configured = await access.GetWorkingCalendarConfigurationAsync(Token);
        var first = configured.ResolveHolidays(_ => locations[0]);
        Assert.Equal("Shared", first.Single(day => day.Date == LocationStart).Name);
        Assert.Equal(
            "Location 0",
            first.Single(day => day.Date == LocationStart.AddDays(200)).Name
        );
        Assert.DoesNotContain(first, day => day.Name == "Location 1");
        Assert.DoesNotContain(configured.ResolveHolidays(), day =>
            day.Date == LocationStart.AddDays(200)
        );
        var shared = await access.GetWorkingCalendarAsync(Token);
        Assert.Equal(400, shared.Holidays.Count);
        Assert.Null(shared.LocationHolidays);
    }

    [Fact]
    public async Task WorkingCalendar_OverTheBudget_IsRejectedBeforeValidationWithoutPersisting()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var admin = fixture.Services(
            owner,
            organization.Id,
            configureServices: services =>
                services.Configure<WorkingCalendarLimits>(limits =>
                {
                    limits.HolidaysPerList = 2;
                    limits.HolidaysPerOrganization = 3;
                })
        );
        var locations = await LocationsAsync(admin, owner, 2);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var initial = await access.GetWorkingCalendarConfigurationAsync(Token);
        var atLimit = new SaveWorkingCalendar(
            initial.TimeZoneId,
            initial.WorkingDays.ToArray(),
            Holidays(SharedStart, 1, "Shared"),
            initial.Version,
            Holidays(LocationStart, 2, "Porto", locations[0])
        );
        var saved = await access.SaveWorkingCalendarAsync(atLimit, Token);
        var history = (await access.GetHistoryAsync(Token)).Count;

        var rejections = new (SaveWorkingCalendar Request, string Code)[]
        {
            (
                atLimit with
                {
                    Holidays = Holidays(SharedStart, 2, "Shared"),
                    ExpectedVersion = saved.Version,
                },
                "organization.working-calendar.holiday-limit"
            ),
            (
                atLimit with
                {
                    Holidays = Holidays(SharedStart, 2, "Shared"),
                    ExpectedVersion = saved.Version,
                    LocationHolidays = null,
                },
                "organization.working-calendar.holiday-limit"
            ),
            (
                atLimit with
                {
                    Holidays = [],
                    ExpectedVersion = saved.Version,
                    LocationHolidays =
                    [
                        .. Holidays(LocationStart, 2, "Porto", locations[0]),
                        .. Holidays(LocationStart, 2, "Unknown", Guid.NewGuid()),
                    ],
                },
                "organization.working-calendar.holiday-limit"
            ),
            (
                atLimit with
                {
                    Holidays = Holidays(SharedStart, 3, "Shared"),
                    ExpectedVersion = saved.Version,
                    LocationHolidays = [],
                },
                "organization.working-calendar.list-holiday-limit"
            ),
            (
                atLimit with
                {
                    Holidays = [],
                    ExpectedVersion = saved.Version,
                    LocationHolidays = Holidays(LocationStart, 3, "Lisbon", locations[1]),
                },
                "organization.working-calendar.list-holiday-limit"
            ),
        };
        foreach (var (request, code) in rejections)
        {
            var rejected = await Assert.ThrowsAsync<AccessValidationException>(() =>
                access.SaveWorkingCalendarAsync(request, Token)
            );
            Assert.Equal(code, rejected.Code);
        }

        var stored = await access.GetWorkingCalendarConfigurationAsync(Token);
        Assert.Equal(saved.Version, stored.Version);
        Assert.Equal(saved.Holidays, stored.Holidays);
        Assert.Equal(saved.LocationHolidays, stored.LocationHolidays);
        Assert.Equal(history, (await access.GetHistoryAsync(Token)).Count);
    }

    [Fact]
    public async Task WorkingCalendar_OverTheDefaultListBudgetOverHttp_ReturnsValidationProblem()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Calendar budget {Guid.NewGuid():N}", Token);
        using var client = fixture.Client(subject);
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var path = $"/api/organizations/{organization.Slug}/working-calendar";
        var initial = (await client.GetFromJsonAsync<WorkingCalendar>(path, Token))!;

        var rejected = await client.PutAsJsonAsync(
            path,
            new SaveWorkingCalendar(
                initial.TimeZoneId,
                initial.WorkingDays.ToArray(),
                Holidays(SharedStart, 401, "Shared"),
                initial.Version
            ),
            Token
        );

        Assert.Equal(HttpStatusCode.UnprocessableEntity, rejected.StatusCode);
        var problem = await rejected.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(
            "urn:umbrine:problem:organization.working-calendar.list-holiday-limit",
            problem.GetProperty("type").GetString()
        );
        Assert.Equal(
            initial.Version,
            (await client.GetFromJsonAsync<WorkingCalendar>(path, Token))!.Version
        );
    }

    [Theory]
    [InlineData(null, null, 400, 4000)]
    [InlineData("50", "500", 50, 500)]
    public void WorkingCalendarLimits_HostConfiguration_BindsDocumentedDefaultsOrOverride(
        string? perList,
        string? perOrganization,
        int expectedPerList,
        int expectedPerOrganization
    )
    {
        using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            if (perList is not null)
                builder.UseSetting("Access:WorkingCalendarLimits:HolidaysPerList", perList);

            if (perOrganization is not null)
                builder.UseSetting(
                    "Access:WorkingCalendarLimits:HolidaysPerOrganization",
                    perOrganization
                );
        });

        var limits = application
            .Services.GetRequiredService<IOptions<WorkingCalendarLimits>>()
            .Value;
        var save = application
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.Single(endpoint =>
                endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName
                == "SaveOrganizationWorkingCalendar"
            );

        Assert.Equal(expectedPerList, limits.HolidaysPerList);
        Assert.Equal(expectedPerOrganization, limits.HolidaysPerOrganization);
        Assert.Equal(
            16 * 1024 + 1536L * expectedPerOrganization,
            save.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize
        );
    }

    [Theory]
    [InlineData(0, 4000)]
    [InlineData(400, 0)]
    [InlineData(400, 399)]
    public void WorkingCalendarLimits_InvalidValues_FailValidation(int perList, int perOrganization)
    {
        using var services = new ServiceCollection()
            .AddAccessModule(fixture.ConnectionString)
            .Configure<WorkingCalendarLimits>(limits =>
            {
                limits.HolidaysPerList = perList;
                limits.HolidaysPerOrganization = perOrganization;
            })
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<WorkingCalendarLimits>>().Value
        );
    }

    private static CalendarHoliday[] Holidays(
        DateOnly start,
        int count,
        string name,
        Guid? locationId = null
    ) =>
        Enumerable
            .Range(0, count)
            .Select(offset => new CalendarHoliday(start.AddDays(offset), name, null, locationId))
            .ToArray();

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync()
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var services = fixture.Services(owner, null);
        return (
            owner,
            await services
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync($"Calendar budget {Guid.NewGuid():N}", Token)
        );
    }

    private static async Task<Guid[]> LocationsAsync(IServiceProvider admin, Guid owner, int count)
    {
        await admin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(OrganizationStructurePermissions.Manage, true, 0), Token);
        var structure = admin.GetRequiredService<IOrganizationStructure>();
        var workspace = new OrganizationStructureWorkspace(0, [], default, []);
        for (var index = 0; index < count; index++)
            workspace = await structure.CreateAsync(
                new(StructureDefinitionKind.Location, $"Office {index}", null, workspace.Version),
                Token
            );

        return Enumerable
            .Range(0, count)
            .Select(index =>
                workspace.Definitions.Single(location => location.Name == $"Office {index}").Id
            )
            .ToArray();
    }

    private sealed record Session(string CsrfToken);
}
