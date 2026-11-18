using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Microsoft.Extensions.Configuration;
using Umbrine.E2E;
using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "25000-25999";

var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var operations = builder.AddProject<Projects.Umbrine_Operator>("operator", launchProfileName: null);
var worker = builder.AddProject<Projects.Umbrine_Worker>("worker", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);

UmbrineTopology.Configure(builder, AppHostProfile.EndToEnd, server, migrator, worker, operations);
server.WithEnvironment("Inference__DeterministicTestClient", "true");
BrowserReview.Configure(builder);

var organization = builder.CreateResourceBuilder<ViteAppResource>("organization-portal");
var personnel = builder.CreateResourceBuilder<ViteAppResource>("personnel-portal");
var growth = builder.CreateResourceBuilder<ViteAppResource>("growth-portal");
var help = builder.CreateResourceBuilder<ViteAppResource>("help-portal");
var hiring = builder.CreateResourceBuilder<ViteAppResource>("hiring-portal");
var operatorPortal = builder.CreateResourceBuilder<ViteAppResource>("operator-portal");
var mail = builder.CreateResourceBuilder<ContainerResource>("mail");
var identity = builder.CreateResourceBuilder<ContainerResource>("identity");
var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
var playwright = builder
    .AddExecutable("playwright", "pnpm", repository, "exec", "playwright", "test")
    .WithExplicitStart()
    .WithEnvironment("UMBRINE_E2E_CI_PLAN", builder.Configuration["Playwright:PlanId"] ?? "")
    .WithEnvironment(
        "UMBRINE_E2E_IDENTITY_ORIGIN",
        identity.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WithEnvironment(
        "UMBRINE_E2E_ORGANIZATION_ORIGIN",
        organization.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WithEnvironment(
        "UMBRINE_E2E_PERSONNEL_ORIGIN",
        personnel.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WithEnvironment(
        "UMBRINE_E2E_MAIL_ORIGIN",
        mail.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WithEnvironment(
        "UMBRINE_E2E_HIRING_ORIGIN",
        hiring.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WithEnvironment(
        "UMBRINE_E2E_OPERATOR_ORIGIN",
        operatorPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WaitFor(operatorPortal)
    .WithEnvironment(
        "UMBRINE_E2E_GROWTH_ORIGIN",
        growth.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WaitFor(growth)
    .WithEnvironment(
        "UMBRINE_E2E_HELP_ORIGIN",
        help.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
    )
    .WaitFor(help)
    .WaitFor(hiring)
    .WaitFor(organization)
    .WaitFor(personnel)
    .WaitFor(worker)
    .ExcludeFromManifest();

foreach (
    var (setting, argument) in new[]
    {
        ("Test", ""),
        ("Grep", "--grep"),
        ("Project", "--project"),
        ("RepeatEach", "--repeat-each"),
        ("TestList", "--test-list"),
        ("Shard", "--shard"),
    }
)
{
    if (builder.Configuration[$"Playwright:{setting}"] is not { Length: > 0 } value)
        continue;

    if (argument.Length > 0)
        playwright.WithArgs(argument);

    playwright.WithArgs(value);
}

await builder.Build().RunAsync();
