using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class InferenceConcurrencyTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InferenceAdmission_HeldProvider_RejectsAcrossModulesWithoutBlockingManualWork(
        bool cancel
    )
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Inference concurrency", Token);
        await using var setup = fixture.Services(owner.Id, organization.Id);
        var grants = setup.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(HiringPermissions.Maintain, true, 0), Token);
        await grants.ChangeAsync(owner.Id, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 100, 10000000);

        var criteria = setup.GetRequiredService<ICriteriaService>();
        var heldCriterion = await criteria.CreateAsync(Token);
        var manualCriterion = await criteria.CreateAsync(Token);
        var applyCriterion = await criteria.CreateAsync(Token);
        var discardCriterion = await criteria.CreateAsync(Token);
        var conversations = setup.GetRequiredService<ICriterionConversations>();
        var applicable = await conversations.GenerateProposalAsync(
            applyCriterion.Slug,
            new(
                applyCriterion.Version,
                "Draft HTTP API guidance",
                CriterionProposalScope.WholeCriterion
            ),
            Token
        );
        var discardable = await conversations.GenerateProposalAsync(
            discardCriterion.Slug,
            new(
                discardCriterion.Version,
                "Draft HTTP API guidance",
                CriterionProposalScope.WholeCriterion
            ),
            Token
        );
        var page = await setup
            .GetRequiredService<IHandbookAuthoring>()
            .CreateAsync(new("guidance", "Guidance", "Policies", 0, "Existing guidance"), Token);

        var clients = new InferenceTestClients();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        clients.BeforeResponse = async cancellationToken =>
        {
            entered.TrySetResult();
            try
            {
                await release.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                cancelled.TrySetResult();
                throw;
            }
        };

        await using var application = CreateApplication(clients);
        using var customer = CreateClient(application, subject);
        await SetCsrfAsync(customer);
        var root = $"/api/organizations/{organization.Slug}";
        var hiring = $"{root}/hiring/criteria";
        var generation = new GenerateCriterionProposal(
            heldCriterion.Version,
            "Draft HTTP API guidance",
            CriterionProposalScope.WholeCriterion
        );
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var running = customer.PostAsJsonAsync(
            $"{hiring}/{heldCriterion.Slug}/conversations",
            generation,
            cancellation.Token
        );
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            var before = await customer.GetFromJsonAsync<OrganizationInferenceAllowanceOverview>(
                $"{root}/inference-allowance",
                Token
            );

            await AssertBusyAsync(
                customer.PostAsJsonAsync(
                    $"{hiring}/{heldCriterion.Slug}/conversations",
                    generation,
                    Token
                ),
                "user"
            );
            await AssertBusyAsync(
                customer.PostAsJsonAsync(
                    $"{hiring}/{applyCriterion.Slug}/conversations/{applicable.Id:D}/refine",
                    new RefineCriterionProposal(
                        applyCriterion.Version,
                        applicable.Version,
                        "Refine HTTP API guidance",
                        CriterionProposalScope.Description
                    ),
                    Token
                ),
                "user"
            );
            await AssertBusyAsync(
                customer.PostAsJsonAsync(
                    $"{root}/handbook/authoring/pages/{page.Slug}/draft-assistant",
                    new DraftHandbookMarkdown("Draft guidance", page.Markdown, page.Version, 0),
                    Token
                ),
                "user"
            );

            // Tenant refusal takes precedence even when the process ceiling has been reached.
            var rejectedSubject = Guid.NewGuid().ToString();
            using var notAdmitted = CreateClient(application, rejectedSubject);
            using var deniedWhileBusy = await notAdmitted
                .PostAsJsonAsync($"{hiring}/{heldCriterion.Slug}/conversations", generation, Token)
                .WaitAsync(TimeSpan.FromSeconds(2), Token);
            Assert.Equal(HttpStatusCode.Forbidden, deniedWhileBusy.StatusCode);
            using var read = await customer.GetAsync($"{hiring}/{heldCriterion.Slug}", Token);
            read.EnsureSuccessStatusCode();
            using var write = await customer.PutAsJsonAsync(
                $"{hiring}/{manualCriterion.Slug}/draft",
                new SaveCriterionDraft(
                    manualCriterion.Draft!.Content with
                    {
                        Name = "Manual change",
                    },
                    "Manual context",
                    manualCriterion.Version
                ),
                Token
            );
            write.EnsureSuccessStatusCode();
            using var applied = await customer.PostAsJsonAsync(
                $"{hiring}/{applyCriterion.Slug}/conversations/{applicable.Id:D}/apply",
                new ApplyCriterionProposal(applyCriterion.Version, applicable.Version),
                Token
            );
            applied.EnsureSuccessStatusCode();
            using var discarded = await customer.PostAsJsonAsync(
                $"{hiring}/{discardCriterion.Slug}/conversations/{discardable.Id:D}/discard",
                new CloseCriterionConversation(discardable.Version),
                Token
            );
            discarded.EnsureSuccessStatusCode();
            Assert.Equal(1, clients.Calls);
            var after = await customer.GetFromJsonAsync<OrganizationInferenceAllowanceOverview>(
                $"{root}/inference-allowance",
                Token
            );
            Assert.Equal(before!.UsedCalls, after!.UsedCalls);
            Assert.Equal(before.ReservedTokenCredits, after.ReservedTokenCredits);

            if (cancel)
            {
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await running);
                await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            }
            else
            {
                release.TrySetResult();
                using var completed = await running.WaitAsync(TimeSpan.FromSeconds(10), Token);
                completed.EnsureSuccessStatusCode();
            }

            clients.BeforeResponse = null;
            // TestServer can complete a cancelled client task before middleware finally blocks run.
            var timer = Stopwatch.StartNew();
            while (true)
            {
                using var next = await customer.PostAsJsonAsync(
                    $"{hiring}/{heldCriterion.Slug}/conversations",
                    generation,
                    Token
                );
                if (next.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    next.EnsureSuccessStatusCode();
                    break;
                }

                Assert.True(
                    timer.Elapsed < TimeSpan.FromSeconds(5),
                    "Admission permit was not released."
                );
                await Task.Delay(10, Token);
            }

            Assert.Equal(2, clients.Calls);
            using var denied = await notAdmitted.PostAsJsonAsync(
                $"{hiring}/{heldCriterion.Slug}/conversations",
                generation,
                Token
            );
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.Equal(2, clients.Calls);
        }
        finally
        {
            release.TrySetResult();
            cancellation.Cancel();
            try
            {
                using var response = await running.WaitAsync(TimeSpan.FromSeconds(10), Token);
            }
            catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task InferenceAdmission_EndpointPolicies_OnlyCoverProviderProducingOperations()
    {
        await using var application = CreateApplication(new InferenceTestClients());
        using var client = application.CreateClient();
        var endpoints = application.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        string[] expected =
        [
            "GenerateCriterionProposal",
            "RefineCriterionProposal",
            "GenerateOpeningTypeProposal",
            "RefineOpeningTypeProposal",
            "GenerateOpeningProposal",
            "RefineOpeningProposal",
            "GenerateOpeningBlueprintProposal",
            "RefineOpeningBlueprintProposal",
            "GenerateInterviewContentProposal",
            "RefineInterviewContentProposal",
            "GenerateInterviewContentBatch",
            "RefineInterviewContentBatch",
            "GenerateCandidateBriefProposal",
            "RefineCandidateBriefProposal",
            "GenerateInterviewPreparationProposal",
            "RefineInterviewPreparationProposal",
            "GenerateInterviewReportProposal",
            "RefineInterviewReportProposal",
            "FormatCandidateText",
            "FormatConsiderationText",
            "FormatOpeningText",
            "GenerateGrowthPlanningDraft",
            "RefineGrowthPlanningDraft",
            "GenerateMyGrowthObjectiveAssistance",
            "RefineMyGrowthObjectiveAssistance",
            "GenerateAssignedGrowthObjectiveAssistance",
            "RefineAssignedGrowthObjectiveAssistance",
            "GeneratePerformanceReviewDraft",
            "RefinePerformanceReviewDraft",
            "SendHandbookDraftInstruction",
            "SendOnboardingDraftInstruction",
            "SendOffboardingDraftInstruction",
            "SendTimeEntryDraftInstruction",
        ];
        var limited = endpoints
            .Where(endpoint =>
                endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null
            )
            .ToArray();
        Assert.Equal(
            expected.Order(StringComparer.Ordinal),
            limited
                .Select(endpoint =>
                    endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName
                )
                .Order(StringComparer.Ordinal)
        );
        Assert.All(limited, endpoint =>
        {
            Assert.Equal(
                TenantRequirement.Required,
                endpoint.Metadata.GetMetadata<TenantRequirementAttribute>()?.Requirement
            );
            Assert.Contains(
                "{organizationSlug}",
                ((RouteEndpoint)endpoint).RoutePattern.RawText,
                StringComparison.Ordinal
            );
            Assert.Equal(
                "inference-concurrency",
                endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()!.PolicyName
            );
            Assert.Contains(
                endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
                metadata => metadata.StatusCode == 429
            );
        });
    }

    private WebApplicationFactory<Program> CreateApplication(
        InferenceTestClients clients,
        int perServer = 1,
        int perUser = 1,
        int perOrganization = 4,
        int? poolSize = null
    )
    {
        var connection = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            MaxPoolSize = poolSize ?? 100,
            ApplicationName = $"inference-concurrency-{Guid.NewGuid():N}",
        };
        return fixture.Application.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Customer", connection.ConnectionString);
            builder.UseSetting("Inference:Concurrency:PerServer", Invariant(perServer));
            builder.UseSetting("Inference:Concurrency:PerUser", Invariant(perUser));
            builder.UseSetting("Inference:Concurrency:PerOrganization", Invariant(perOrganization));
            builder.ConfigureServices(services =>
                services.AddSingleton<IInferenceChatClients>(clients)
            );
        });
    }

    private static string Invariant(int value) =>
        value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static HttpClient CreateClient(
        WebApplicationFactory<Program> application,
        string subject
    )
    {
        var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", subject);
        return client;
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<CustomerSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
    }

    private static async Task AssertBusyAsync(Task<HttpResponseMessage> response, string scope)
    {
        using var result = await response.WaitAsync(TimeSpan.FromSeconds(2), Token);
        Assert.Equal(HttpStatusCode.TooManyRequests, result.StatusCode);
        var problem = await result.Content.ReadFromJsonAsync<ProblemDetails>(Token);
        Assert.Equal("inference.concurrent-request-limit", problem!.Title);
        Assert.Equal("urn:umbrine:problem:inference.concurrent-request-limit", problem.Type);
        Assert.Null(problem.Detail);
        Assert.Equal(scope, ((JsonElement)problem.Extensions["scope"]!).GetString());
    }

    private sealed record CustomerSession(string CsrfToken);
}
