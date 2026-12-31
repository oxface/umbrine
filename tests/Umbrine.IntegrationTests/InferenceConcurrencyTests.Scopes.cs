using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Server.Inference;

namespace Umbrine.IntegrationTests;

public sealed partial class InferenceConcurrencyTests
{
    [Fact]
    public async Task InferenceAdmission_HostDisposal_DisposesChainAndAllOwnedLimiters()
    {
        using var permits = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
            RateLimitPartition.GetConcurrencyLimiter("test", _ => new ConcurrencyLimiterOptions
            {
                PermitLimit = 3,
                QueueLimit = 0,
            })
        );
        using var user = new DisposalRecordingLimiter(permits);
        using var organization = new DisposalRecordingLimiter(permits);
        using var server = new DisposalRecordingLimiter(permits);
        var request = new DefaultHttpContext();
        PartitionedRateLimiter<HttpContext> chain;

        // The application is built but never run: a running one also disposes itself when it stops,
        // and its second disposal returns before the first one has finished.
        var builder = WebApplication.CreateBuilder();
        builder.AddCustomerInference(fixture.ConnectionString);
        builder.Services.AddSingleton(_ => new InferenceAdmission(user, organization, server));
        await using (var application = builder.Build())
        {
            chain = application
                .Services.GetRequiredService<IOptions<RateLimiterOptions>>()
                .Value.GlobalLimiter!;
            using var lease = chain.AttemptAcquire(request);
            Assert.True(lease.IsAcquired);
        }

        Assert.Throws<ObjectDisposedException>(() => chain.AttemptAcquire(request));
        Assert.True(user.IsDisposed);
        Assert.True(organization.IsDisposed);
        Assert.True(server.IsDisposed);
    }

    [Fact]
    public async Task InferenceAdmission_Defaults_AreOnePerUserFourPerOrganizationAndThirtyTwoPerServer()
    {
        var defaults = fixture
            .Application.Services.GetRequiredService<IOptions<InferenceConcurrencyLimits>>()
            .Value;
        Assert.Equal(1, defaults.PerUser);
        Assert.Equal(4, defaults.PerOrganization);
        Assert.Equal(32, defaults.PerServer);

        await using var configured = fixture.Application.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Inference:Concurrency:PerUser", "2");
            builder.UseSetting("Inference:Concurrency:PerOrganization", "3");
            builder.UseSetting("Inference:Concurrency:PerServer", "5");
        });
        var bound = configured
            .Services.GetRequiredService<IOptions<InferenceConcurrencyLimits>>()
            .Value;
        Assert.Equal((2, 3, 5), (bound.PerUser, bound.PerOrganization, bound.PerServer));
    }

    [Theory]
    [InlineData("PerUser", 0, 4)]
    [InlineData("PerUser", -1, 4)]
    [InlineData("PerOrganization", 0, 4)]
    [InlineData("PerOrganization", -1, 4)]
    [InlineData("PerServer", 0, 4)]
    [InlineData("PerServer", -1, 4)]
    [InlineData("PerServer", 3, 4)]
    public async Task InferenceAdmission_InvalidLimit_RejectsStartup(
        string limit,
        int value,
        int poolSize
    )
    {
        var connection = new Npgsql.NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            MaxPoolSize = poolSize,
            ApplicationName = $"inference-limits-{Guid.NewGuid():N}",
        };
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Customer", connection.ConnectionString);
            builder.UseSetting("Inference:Concurrency:PerServer", "1");
            builder.UseSetting($"Inference:Concurrency:{limit}", Invariant(value));
        });
        var error = await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await Task.Yield();
            using var client = application.CreateClient();
        });
        Assert.Contains($"Inference:Concurrency:{limit}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InferenceAdmission_SecondRequestBySameUser_RejectsWithUserScopeWhileColleagueSucceeds()
    {
        var workspace = await CreateWorkspaceAsync(2);
        var clients = new InferenceTestClients();
        var release = Hold(clients);
        await using var application = CreateApplication(clients, perServer: 8);
        var tasks = new List<Task<HttpResponseMessage>>();
        try
        {
            using var owner = await SignInAsync(application, workspace.Members[0]);
            using var colleague = await SignInAsync(application, workspace.Members[1]);
            tasks.Add(Generate(owner, workspace, workspace.Members[0]));
            await WaitForCallsAsync(clients, 1);

            await AssertBusyAsync(Generate(owner, workspace, workspace.Members[0]), "user");

            tasks.Add(Generate(colleague, workspace, workspace.Members[1]));
            await WaitForCallsAsync(clients, 2);

            await ReleaseAsync(release, tasks);
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [Fact]
    public async Task InferenceAdmission_FifthRequestInOneOrganization_RejectsWithOrganizationScopeWhileAnotherOrganizationSucceeds()
    {
        var workspace = await CreateWorkspaceAsync(5);
        var other = await CreateWorkspaceAsync(1);
        var clients = new InferenceTestClients();
        var release = Hold(clients);
        await using var application = CreateApplication(clients, perServer: 8);
        var tasks = new List<Task<HttpResponseMessage>>();
        try
        {
            var sessions = new List<HttpClient>();
            foreach (var member in workspace.Members)
                sessions.Add(await SignInAsync(application, member));
            using var outsider = await SignInAsync(application, other.Members[0]);
            try
            {
                for (var index = 0; index < 4; index++)
                    tasks.Add(Generate(sessions[index], workspace, workspace.Members[index]));
                await WaitForCallsAsync(clients, 4);

                await AssertBusyAsync(
                    Generate(sessions[4], workspace, workspace.Members[4]),
                    "organization"
                );

                tasks.Add(Generate(outsider, other, other.Members[0]));
                await WaitForCallsAsync(clients, 5);

                await ReleaseAsync(release, tasks);
            }
            finally
            {
                sessions.ForEach(session => session.Dispose());
            }
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [Fact]
    public async Task InferenceAdmission_RequestBeyondTheProcessCeiling_RejectsWithServerScope()
    {
        var workspace = await CreateWorkspaceAsync(4);
        var other = await CreateWorkspaceAsync(1);
        var clients = new InferenceTestClients();
        var release = Hold(clients);
        await using var application = CreateApplication(clients, perServer: 3);
        var tasks = new List<Task<HttpResponseMessage>>();
        try
        {
            var sessions = new List<HttpClient>();
            foreach (var member in workspace.Members)
                sessions.Add(await SignInAsync(application, member));
            using var outsider = await SignInAsync(application, other.Members[0]);
            try
            {
                for (var index = 0; index < 3; index++)
                    tasks.Add(Generate(sessions[index], workspace, workspace.Members[index]));
                await WaitForCallsAsync(clients, 3);

                await AssertBusyAsync(
                    Generate(sessions[3], workspace, workspace.Members[3]),
                    "server"
                );
                await AssertBusyAsync(Generate(outsider, other, other.Members[0]), "server");

                await ReleaseAsync(release, tasks);
            }
            finally
            {
                sessions.ForEach(session => session.Dispose());
            }
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [Fact]
    public async Task InferenceAdmission_OrganizationAddressInAnotherCase_SharesTheOrganizationPartition()
    {
        var workspace = await CreateWorkspaceAsync(2);
        var clients = new InferenceTestClients();
        var release = Hold(clients);
        await using var application = CreateApplication(clients, perServer: 8, perOrganization: 1);
        var tasks = new List<Task<HttpResponseMessage>>();
        try
        {
            using var first = await SignInAsync(application, workspace.Members[0]);
            using var second = await SignInAsync(application, workspace.Members[1]);
            tasks.Add(Generate(first, workspace, workspace.Members[0]));
            await WaitForCallsAsync(clients, 1);

            await AssertBusyAsync(
                Generate(
                    second,
                    workspace,
                    workspace.Members[1],
                    workspace.Slug.ToUpperInvariant()
                ),
                "organization"
            );

            await ReleaseAsync(release, tasks);
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [Fact]
    public async Task InferenceAdmission_OrganizationChangesAddressDuringGeneration_KeepsOneOrganizationCeiling()
    {
        var workspace = await CreateWorkspaceAsync(2);
        var other = await CreateWorkspaceAsync(1);
        var clients = new InferenceTestClients();
        var release = Hold(clients);
        await using var application = CreateApplication(clients, perServer: 3, perOrganization: 1);
        using var owner = await SignInAsync(application, workspace.Members[0]);
        using var colleague = await SignInAsync(application, workspace.Members[1]);
        using var outsider = await SignInAsync(application, other.Members[0]);
        var tasks = new List<Task<HttpResponseMessage>>();
        try
        {
            var root = $"/api/organizations/{workspace.Slug}";
            var before = await owner.GetFromJsonAsync<OrganizationSummary>(root, Token);
            tasks.Add(Generate(owner, workspace, workspace.Members[0]));
            await WaitForCallsAsync(clients, 1);

            var canonical = $"renamed-{Guid.NewGuid():N}";
            using var rename = await owner.PutAsJsonAsync(
                $"{root}/slug",
                new { Slug = canonical, ExpectedVersion = before!.Version },
                Token
            );
            rename.EnsureSuccessStatusCode();

            var member = workspace.Members[1];
            await AssertBusyAsync(
                Generate(colleague, workspace, member, canonical),
                "organization"
            );
            await AssertBusyAsync(Generate(colleague, workspace, member), "organization");
            using var refused = await Generate(outsider, workspace, member)
                .WaitAsync(TimeSpan.FromSeconds(2), Token);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            var refusal = await refused.Content.ReadFromJsonAsync<ProblemDetails>(Token);
            Assert.Equal("access.denied", refusal!.Title);
            Assert.DoesNotContain("scope", refusal.Extensions.Keys);

            tasks.Add(Generate(outsider, other, other.Members[0]));
            await WaitForCallsAsync(clients, 2);
            await ReleaseAsync(release, tasks);

            using var historical = await Generate(colleague, workspace, member);
            Assert.Equal(HttpStatusCode.TemporaryRedirect, historical.StatusCode);
            Assert.Equal(
                $"/api/organizations/{canonical}/hiring/criteria/{member.Criterion.Slug}/conversations",
                historical.Headers.Location?.OriginalString
            );
            using var recovered = await Generate(colleague, workspace, member, canonical);
            recovered.EnsureSuccessStatusCode();
            Assert.Equal(3, clients.Calls);
        }
        finally
        {
            release.TrySetResult();
        }
    }

    private static TaskCompletionSource Hold(InferenceTestClients clients)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        clients.BeforeResponse = cancellationToken => release.Task.WaitAsync(cancellationToken);
        return release;
    }

    private static async Task ReleaseAsync(
        TaskCompletionSource release,
        List<Task<HttpResponseMessage>> tasks
    )
    {
        release.TrySetResult();
        foreach (var task in tasks)
        {
            using var response = await task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            response.EnsureSuccessStatusCode();
        }
    }

    private static async Task WaitForCallsAsync(InferenceTestClients clients, int calls)
    {
        var timer = Stopwatch.StartNew();
        while (clients.Calls < calls)
        {
            Assert.True(
                timer.Elapsed < TimeSpan.FromSeconds(10),
                $"Expected {calls} admitted provider calls but saw {clients.Calls}."
            );
            await Task.Delay(10, Token);
        }

        // A later extra admission would be a limiter leak; give it a moment to surface.
        await Task.Delay(50, Token);
        Assert.Equal(calls, clients.Calls);
    }

    private static Task<HttpResponseMessage> Generate(
        HttpClient client,
        Workspace workspace,
        Member member,
        string? slug = null
    ) =>
        client.PostAsJsonAsync(
            $"/api/organizations/{slug ?? workspace.Slug}/hiring/criteria/{member.Criterion.Slug}/conversations",
            new GenerateCriterionProposal(
                member.Criterion.Version,
                "Draft HTTP API guidance",
                CriterionProposalScope.WholeCriterion
            ),
            Token
        );

    private static async Task<HttpClient> SignInAsync(
        WebApplicationFactory<Program> application,
        Member member
    )
    {
        var client = CreateClient(application, member.Subject);
        await SetCsrfAsync(client);
        return client;
    }

    // One organization whose members can each generate on their own criterion.
    private async Task<Workspace> CreateWorkspaceAsync(int members)
    {
        var added = new List<Member>();
        var ownerSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Inference scopes {Guid.NewGuid():N}", Token);
        await using var setup = fixture.Services(owner.Id, organization.Id);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        var grants = setup.GetRequiredService<IBusinessPermissions>();
        var criteria = setup.GetRequiredService<ICriteriaService>();

        async Task AddAsync(string subject, Guid user)
        {
            await grants.ChangeAsync(user, new(HiringPermissions.Maintain, true, 0), Token);
            added.Add(new(subject, await criteria.CreateAsync(Token)));
        }

        await AddAsync(ownerSubject, owner.Id);
        for (var index = 1; index < members; index++)
        {
            var subject = Guid.NewGuid().ToString();
            var account = await fixture.Account(subject);
            var email = $"{account.Id:N}@example.test";
            var invitation = await setup
                .GetRequiredService<IOrganizationInvitations>()
                .CreateAsync(email, Token);
            await using var recipient = fixture.Services(account.Id, null, email);
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);
            await AddAsync(subject, account.Id);
        }

        return new(organization.Slug, added);
    }

    private sealed record Member(string Subject, CriterionDetail Criterion);

    private sealed record Workspace(string Slug, IReadOnlyList<Member> Members);

    /// <summary>
    /// Records its disposal but still grants permits, so that only a disposed chain can refuse them.
    /// </summary>
    private sealed class DisposalRecordingLimiter(PartitionedRateLimiter<HttpContext> inner)
        : PartitionedRateLimiter<HttpContext>
    {
        internal bool IsDisposed { get; private set; }

        public override RateLimiterStatistics? GetStatistics(HttpContext resource) =>
            inner.GetStatistics(resource);

        protected override RateLimitLease AttemptAcquireCore(
            HttpContext resource,
            int permitCount
        ) => inner.AttemptAcquire(resource, permitCount);

        protected override ValueTask<RateLimitLease> AcquireAsyncCore(
            HttpContext resource,
            int permitCount,
            CancellationToken cancellationToken
        ) => inner.AcquireAsync(resource, permitCount, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
