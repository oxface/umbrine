using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OperatorV1Tests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Support_MigrationWithoutRuntimeCredentials_InstallsPrivatePageProjection()
    {
        var databaseName = $"umbrine_support_test_{Guid.NewGuid():N}";
        await using var administration = new NpgsqlConnection(fixture.SetupConnectionString);
        await administration.OpenAsync(Token);
        await using var create = new NpgsqlCommand(
            $"CREATE DATABASE {databaseName}",
            administration
        );
        await create.ExecuteNonQueryAsync(Token);

        try
        {
            var setup = new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
            {
                Database = databaseName,
                Pooling = false,
            }.ConnectionString;
            await FoundationFixture.RunMigratorAsync(setup);

            await using var connection = new NpgsqlConnection(setup);
            await connection.OpenAsync(Token);
            await using var read = new NpgsqlCommand(
                """
                SELECT to_regprocedure('handbook.read_support_page(uuid,uuid,text,text)')
                       IS NOT NULL
                """,
                connection
            );
            Assert.Equal(true, await read.ExecuteScalarAsync(Token));

            read.CommandText = """
                SELECT has_function_privilege(
                    'umbrine_customer', 'handbook.read_support_page(uuid,uuid,text,text)', 'EXECUTE'
                ) OR has_function_privilege(
                    'umbrine_operator', 'handbook.read_support_page(uuid,uuid,text,text)', 'EXECUTE'
                ) OR has_table_privilege('umbrine_operator', 'handbook.pages', 'SELECT')
                """;
            Assert.Equal(false, await read.ExecuteScalarAsync(Token));
        }
        finally
        {
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE {databaseName}",
                administration
            );
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Support_RequiresScopedApproval_RevocationAndRepublicationBlockReads()
    {
        var subject = $"owner-{Guid.NewGuid():N}";
        var owner = await fixture.Account(subject);
        await using var registration = fixture.Services(owner.Id, null);
        var organization = await registration
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Support Studio", Token);
        await using var services = fixture.Services(owner.Id, organization.Id);
        var grants = services.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(owner.Id, new(HandbookPermissions.Publish, true, 0), Token);

        var authoring = services.GetRequiredService<IHandbookAuthoring>();
        var draft = await authoring.CreateAsync(
            new("expense-policy", "Expense policy", "Finance", 0, "Published guidance."),
            Token
        );
        var publication = await authoring.PublishAsync(draft.Slug, draft.Version, Token);
        var privateDraft = await authoring.SaveDraftAsync(
            draft.Slug,
            new("Expense policy", "Finance", 0, "Private draft revision.", publication.Version),
            Token
        );

        await using var operatorHost = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Workforce(
            operatorHost,
            "operator-quinn",
            "umbrine.operations,umbrine.support.manage"
        );
        using var otherStaff = Workforce(
            operatorHost,
            "operator-jordan",
            "umbrine.operations,umbrine.support.manage"
        );
        using var reader = Workforce(operatorHost, "operator-observer", "umbrine.operations");
        using var customer = fixture.Client(subject);
        await SetCsrfAsync(staff);
        await SetCsrfAsync(customer);
        var operationPath = $"/api/operations/organizations/{organization.Slug}/support";
        var customerPath = $"/api/organizations/{organization.Slug}/support";
        using (var insufficient = await reader.GetAsync(operationPath, Token))
            Assert.Equal(HttpStatusCode.Forbidden, insufficient.StatusCode);

        var request = await ReadAsync<SupportSession>(
            await staff.PostAsJsonAsync(
                operationPath,
                new RequestSupportSession("Verify the employee-facing policy."),
                Token
            )
        );
        var pagePath = $"{operationPath}/{request.Id:D}/page";
        using (var before = await staff.GetAsync(pagePath, Token))
            Assert.Equal(HttpStatusCode.NotFound, before.StatusCode);

        var approval = new ApproveSupportSession(owner.Id, draft.Slug, 15, request.Version);
        var approvePath = $"{customerPath}/{request.Id:D}/approve";
        using (var byAdminOnly = await customer.PostAsJsonAsync(approvePath, approval, Token))
            Assert.Equal(HttpStatusCode.Forbidden, byAdminOnly.StatusCode);

        await grants.ChangeAsync(owner.Id, new(SupportPermissions.Approve, true, 0), Token);
        using (
            var invalid = await customer.PostAsJsonAsync(
                approvePath,
                approval with
                {
                    DurationMinutes = 1,
                },
                Token
            )
        )
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);

        var approved = await ReadAsync<SupportSession>(
            await customer.PostAsJsonAsync(approvePath, approval, Token)
        );
        Assert.Equal(SupportSessionStatus.Approved, approved.Status);
        Assert.Equal(owner.Id, approved.ApprovedBy);
        using (var foreign = await otherStaff.GetAsync(pagePath, Token))
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        using (var response = await staff.GetAsync(pagePath, Token))
        {
            response.EnsureSuccessStatusCode();
            Assert.True(response.Headers.CacheControl?.NoStore);
            var result = await response.Content.ReadFromJsonAsync<SupportPage>(Token);
            Assert.Equal("Published guidance.", result!.Markdown);
            Assert.Equal(publication.PublishedVersion, result.Version);
        }

        var history = await customer.GetFromJsonAsync<PagedResult<SupportPageRead>>(
            $"{customerPath}/history",
            Token
        );
        var read = Assert.Single(history!.Items);
        Assert.Equal(
            ("operator-quinn", owner.Id, owner.Id, draft.Slug),
            (read.OperatorName, read.EffectiveUserId, read.ApprovedBy, read.PageSlug)
        );

        await authoring.PublishAsync(draft.Slug, privateDraft.Version, Token);
        using (var afterPublication = await staff.GetAsync(pagePath, Token))
            Assert.Equal(HttpStatusCode.NotFound, afterPublication.StatusCode);

        var revoked = await ReadAsync<SupportSession>(
            await customer.PostAsJsonAsync(
                $"{customerPath}/{request.Id:D}/revoke",
                new RevokeSupportSession(approved.Version),
                Token
            )
        );
        Assert.Equal(SupportSessionStatus.Revoked, revoked.Status);
        using var after = await staff.GetAsync(pagePath, Token);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Support_CustomerAdmissionChanges_RequiresFreshConsent(bool readmitApprover)
    {
        var founder = await fixture.Account($"founder-{Guid.NewGuid():N}");
        var approverSubject = $"approver-{Guid.NewGuid():N}";
        var approver = await fixture.Account(approverSubject);
        var effectiveMember = await fixture.Account($"reader-{Guid.NewGuid():N}");
        await using var registration = fixture.Services(founder.Id, null);
        var organization = await registration
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Continuing customer consent", Token);
        await using var owner = fixture.Services(founder.Id, organization.Id);
        var access = owner.GetRequiredService<IOrganizationAccess>();

        async Task<string> AdmitAsync(ApplicationUser account)
        {
            var email = $"{account.Id:N}@example.test";
            var invitation = await owner
                .GetRequiredService<IOrganizationInvitations>()
                .CreateAsync(email, Token);
            await using var admission = fixture.Services(account.Id, null, email);
            await admission
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);
            return email;
        }

        var approverEmail = await AdmitAsync(approver);
        await AdmitAsync(effectiveMember);
        var grants = owner.GetRequiredService<IBusinessPermissions>();
        var supportGrant = await grants.ChangeAsync(
            approver.Id,
            new(SupportPermissions.Approve, true, 0),
            Token
        );
        await grants.ChangeAsync(founder.Id, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(founder.Id, new(HandbookPermissions.Publish, true, 0), Token);
        var authoring = owner.GetRequiredService<IHandbookAuthoring>();
        var draft = await authoring.CreateAsync(
            new("customer-policy", "Customer policy", "Operations", 0, "Published guidance."),
            Token
        );
        await authoring.PublishAsync(draft.Slug, draft.Version, Token);

        await using var operatorHost = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Workforce(
            operatorHost,
            "operator-consent",
            "umbrine.operations,umbrine.support.manage"
        );
        using var customer = fixture.Client(approverSubject, approverEmail);
        await SetCsrfAsync(staff);
        await SetCsrfAsync(customer);
        var operatorPath = $"/api/operations/organizations/{organization.Slug}/support";
        var customerPath = $"/api/organizations/{organization.Slug}/support";
        async Task<string> ApproveNewRequestAsync()
        {
            var requested = await ReadAsync<SupportSession>(
                await staff.PostAsJsonAsync(
                    operatorPath,
                    new RequestSupportSession("Confirm the published policy."),
                    Token
                )
            );
            var approved = await ReadAsync<SupportSession>(
                await customer.PostAsJsonAsync(
                    $"{customerPath}/{requested.Id:D}/approve",
                    new ApproveSupportSession(
                        effectiveMember.Id,
                        draft.Slug,
                        15,
                        requested.Version
                    ),
                    Token
                )
            );
            Assert.Equal(SupportSessionStatus.Approved, approved.Status);
            return $"{operatorPath}/{requested.Id:D}/page";
        }

        var originalPath = await ApproveNewRequestAsync();
        using (var before = await staff.GetAsync(originalPath, Token))
            Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var target = readmitApprover ? approver : effectiveMember;
        async Task<MembershipSummary> MembershipAsync() =>
            Assert.Single(await access.ListMembersAsync(Token), member =>
                member.UserId == target.Id
            );

        await access.SuspendMembershipAsync(target.Id, (await MembershipAsync()).Version, Token);
        using (var suspended = await staff.GetAsync(originalPath, Token))
            Assert.Equal(HttpStatusCode.NotFound, suspended.StatusCode);

        await access.ReadmitMembershipAsync(
            target.Id,
            new((await MembershipAsync()).Version, "Returning to the organization"),
            Token
        );
        if (readmitApprover)
            await grants.ChangeAsync(
                approver.Id,
                new(SupportPermissions.Approve, true, supportGrant.Version + 1),
                Token
            );

        var freshPath = await ApproveNewRequestAsync();
        using (var renewed = await staff.GetAsync(freshPath, Token))
            Assert.Equal(HttpStatusCode.OK, renewed.StatusCode);

        using var stale = await staff.GetAsync(originalPath, Token);
        Assert.Equal(HttpStatusCode.NotFound, stale.StatusCode);
    }

    [Fact]
    public async Task DemoAndPublishing_KeepFundingAndCapabilityDecisionsIndependent()
    {
        var owner = await fixture.Account($"demo-{Guid.NewGuid():N}");
        await using var global = fixture.Services(owner.Id, null);
        var demo = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateDemoAsync("Demo studio", Token);
        Assert.True(demo.IsDemo);

        await using var local = fixture.Services(owner.Id, demo.Id);
        var calendar = await local
            .GetRequiredService<IOrganizationAccess>()
            .GetWorkingCalendarAsync(Token);
        Assert.NotEmpty(calendar.Holidays);

        await using var operatorHost = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Workforce(
            operatorHost,
            "operator-quinn",
            "umbrine.operations,umbrine.capabilities.manage"
        );
        await SetCsrfAsync(staff);
        var root = $"/api/operations/organizations/{demo.Slug}";
        Assert.True((await staff.GetFromJsonAsync<OperationsOrganization>(root, Token))!.IsDemo);
        var allowance = await staff.GetFromJsonAsync<AllowanceOverview>($"{root}/allowance", Token);
        Assert.Equal(0, allowance!.Policy.MonthlyCalls);

        var publishing = local.GetRequiredService<IExpertPublishingAccess>();
        var defaultPolicy = await publishing.GetAsync(Token);
        await publishing.EnsureAvailableAsync(Token);
        var disabled = await publishing.ChangeAsync(
            new(false, defaultPolicy.OrganizationVersion),
            Token
        );
        Assert.True(disabled.Policy.Entitled);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            publishing.EnsureAvailableAsync(Token)
        );

        var policyPath = $"{root}/expert-publishing";
        var rollout = await ReadAsync<ExpertPublishingAvailability>(
            await staff.PutAsJsonAsync(
                policyPath,
                new ChangeExpertPublishingPolicy(true, false, 0, "Pilot rollout"),
                Token
            )
        );
        Assert.False(rollout.Policy.RolloutEligible);
        Assert.False(rollout.OrganizationEnabled);
        using (
            var stale = await staff.PutAsJsonAsync(
                policyPath,
                new ChangeExpertPublishingPolicy(false, true, 0, "Stale change"),
                Token
            )
        )
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        await publishing.ChangeAsync(new(true, disabled.OrganizationVersion), Token);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            publishing.EnsureAvailableAsync(Token)
        );
        var history = await staff.GetFromJsonAsync<PagedResult<ExpertPublishingHistory>>(
            $"{policyPath}/history",
            Token
        );
        Assert.Equal("Pilot rollout", Assert.Single(history!.Items).Details.Reason);
        Assert.Equal(
            allowance,
            await staff.GetFromJsonAsync<AllowanceOverview>($"{root}/allowance", Token)
        );
    }

    private static HttpClient Workforce(OperatorApplication app, string subject, string roles)
    {
        var client = app.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", subject);
        client.DefaultRequestHeaders.Add("Test-Roles", roles);
        return client;
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<Session>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        using (response)
        {
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<T>(Token))!;
        }
    }

    private sealed record Session(string CsrfToken);
}
