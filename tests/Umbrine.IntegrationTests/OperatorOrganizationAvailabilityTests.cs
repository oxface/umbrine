using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OperatorOrganizationAvailabilityTests(FoundationFixture fixture)
{
    private const string AvailabilityRole = "umbrine.organizations.manage-availability";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OrganizationAvailability_SuspensionAndActivation_ChangeAdmissionAndPreserveHistory()
    {
        var subject = $"organization-owner-{Guid.NewGuid():N}";
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var directory = global.GetRequiredService<IOrganizationAccess>();
        var organization = await directory.CreateAsync("Northstar Studio", Token);
        var other = await directory.CreateAsync("Fjord Studio", Token);
        await using var selected = fixture.Services(owner.Id, organization.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        var addressed = await access.ChangeSlugAsync(
            "northstar-operations",
            organization.Version,
            Token
        );
        var invitation = await selected
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("incoming@example.test", Token);
        var invitePath = $"/api/invitations/{invitation.Token}";
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 16, 1_000);

        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Staff(app);
        using var customer = fixture.Client(subject);
        using var recipient = fixture.Client(
            $"incoming-{Guid.NewGuid():N}",
            "incoming@example.test"
        );
        var operationPath = $"/api/operations/organizations/{addressed.Slug}";
        var availabilityPath = $"{operationPath}/availability";
        var customerPath = $"/api/organizations/{addressed.Slug}";
        await SetCsrfAsync(staff);
        await SetCsrfAsync(recipient);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync(customerPath, Token)).StatusCode);
        Assert.Equal(
            new OrganizationAvailabilityState(true, 0),
            await staff.GetFromJsonAsync<OrganizationAvailabilityState>(availabilityPath, Token)
        );
        var allowanceBefore = await staff.GetFromJsonAsync<AllowanceOverview>(
            $"{operationPath}/allowance",
            Token
        );

        var suspended = await staff.PutAsJsonAsync(
            availabilityPath,
            new ChangeOrganizationAvailability(false, 0, "Temporary tenant safety hold"),
            Token
        );
        suspended.EnsureSuccessStatusCode();
        Assert.Equal(
            new OrganizationAvailabilityState(false, 1),
            await suspended.Content.ReadFromJsonAsync<OrganizationAvailabilityState>(Token)
        );

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customer.GetAsync(customerPath, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customer.GetAsync($"/api/organizations/{organization.Slug}", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await customer.GetAsync($"/api/organizations/{other.Slug}", Token)).StatusCode
        );
        var list = await customer.GetFromJsonAsync<OrganizationSummary[]>(
            "/api/organizations",
            Token
        );
        Assert.Equal(other.Id, Assert.Single(list!).Id);
        Assert.False(
            (await staff.GetFromJsonAsync<OperationsOrganization>(operationPath, Token))!.IsActive
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await recipient.GetAsync(invitePath, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await recipient.PostAsync($"{invitePath}/accept", null, Token)).StatusCode
        );

        var restored = await staff.PutAsJsonAsync(
            availabilityPath,
            new ChangeOrganizationAvailability(true, 1, "Hold resolved"),
            Token
        );
        restored.EnsureSuccessStatusCode();
        Assert.Equal(
            new OrganizationAvailabilityState(true, 2),
            await restored.Content.ReadFromJsonAsync<OrganizationAvailabilityState>(Token)
        );
        Assert.Equal(
            addressed,
            await customer.GetFromJsonAsync<OrganizationSummary>(customerPath, Token)
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await recipient.PostAsync($"{invitePath}/accept", null, Token)).StatusCode
        );
        Assert.Equal(
            allowanceBefore,
            await staff.GetFromJsonAsync<AllowanceOverview>($"{operationPath}/allowance", Token)
        );

        var history = await staff.GetFromJsonAsync<
            PagedResult<OrganizationAvailabilityHistoryEntry>
        >($"{availabilityPath}/history", Token);
        Assert.Equal(2, history!.TotalCount);
        Assert.Collection(
            history.Items,
            entry =>
            {
                var details = Assert.IsType<OrganizationAvailabilityChangedV1>(entry.Details);
                Assert.Equal("Hold resolved", details.Reason);
                Assert.Equal("https://workforce.test", details.Issuer);
                Assert.Equal("operator-casey", details.Subject);
                Assert.Equal(new(false, 1), details.Before);
                Assert.Equal(new(true, 2), details.After);
            },
            entry => Assert.Equal("Temporary tenant safety hold", entry.Details!.Reason)
        );
        var otherHistory = await staff.GetFromJsonAsync<
            PagedResult<OrganizationAvailabilityHistoryEntry>
        >($"/api/operations/organizations/{other.Slug}/availability/history", Token);
        Assert.Empty(otherHistory!.Items);
    }

    [Fact]
    public async Task OrganizationAvailability_RejectsUnauthorizedStaleAndInvalidChanges_OncePerVersion()
    {
        var account = await fixture.Account($"operator-scope-{Guid.NewGuid():N}");
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Availability scope", Token);
        var path = $"/api/operations/organizations/{organization.Slug}/availability";

        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Staff(app);
        using var allowances = Staff(app, "umbrine.operations,umbrine.allowances.manage");
        using var customerIssuer = Staff(app, issuer: "https://identity.test");
        var suspend = new ChangeOrganizationAvailability(false, 0, "Review access");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await staff.PutAsJsonAsync(path, suspend, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await allowances.PutAsJsonAsync(path, suspend, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customerIssuer.PutAsJsonAsync(path, suspend, Token)).StatusCode
        );
        Assert.Equal(HttpStatusCode.OK, (await allowances.GetAsync(path, Token)).StatusCode);

        await SetCsrfAsync(staff);
        var allowance = new ChangeAllowance(1, 100, 0, "Separate role");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await staff.PutAsJsonAsync(
                    $"/api/operations/organizations/{organization.Slug}/allowance",
                    allowance,
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await staff.PutAsJsonAsync(
                    "/api/operations/organizations/missing-organization/availability",
                    suspend,
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await staff.PutAsJsonAsync(path, suspend with { Reason = " " }, Token)).StatusCode
        );

        var competing = await Task.WhenAll(
            staff.PutAsJsonAsync(path, suspend, Token),
            staff.PutAsJsonAsync(path, suspend with { Reason = "Concurrent decision" }, Token)
        );
        Assert.Single(competing, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(competing, response => response.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in competing)
            response.Dispose();

        var repeated = await staff.PutAsJsonAsync(
            path,
            suspend with
            {
                ExpectedVersion = 1,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        var history = await staff.GetFromJsonAsync<
            PagedResult<OrganizationAvailabilityHistoryEntry>
        >($"{path}/history", Token);
        Assert.Single(history!.Items);
    }

    [Fact]
    public async Task OrganizationAvailability_AuditWriteFails_LeavesAdmissionUnchanged()
    {
        var account = await fixture.Account($"operator-audit-{Guid.NewGuid():N}");
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Availability audit rollback", Token);
        var url = $"/api/operations/organizations/{organization.Slug}/availability";

        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var reject = new NpgsqlCommand(
            $"""
            ALTER TABLE access.organization_availability_history
            ADD CONSTRAINT reject_availability_{organization.Id:N}
            CHECK (tenant_key <> '{organization.Id:D}')
            """,
            connection
        );
        await reject.ExecuteNonQueryAsync(Token);
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Staff(app);
        await SetCsrfAsync(staff);

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await staff.PutAsJsonAsync(
                    url,
                    new ChangeOrganizationAvailability(false, 0, "Forced audit failure"),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            new OrganizationAvailabilityState(true, 0),
            await staff.GetFromJsonAsync<OrganizationAvailabilityState>(url, Token)
        );
        Assert.Empty(
            (
                await staff.GetFromJsonAsync<PagedResult<OrganizationAvailabilityHistoryEntry>>(
                    $"{url}/history",
                    Token
                )
            )!.Items
        );
    }

    private static HttpClient Staff(
        OperatorApplication app,
        string roles = $"umbrine.operations,{AvailabilityRole}",
        string issuer = "https://workforce.test"
    )
    {
        var client = app.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", "operator-casey");
        client.DefaultRequestHeaders.Add("Test-Issuer", issuer);
        client.DefaultRequestHeaders.Add("Test-Roles", roles);
        return client;
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<Session>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
    }

    private sealed record Session(string CsrfToken);
}
