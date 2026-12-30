using Umbrine.E2E;
using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "25000-25999";

#pragma warning disable CS0618 // AddDotnetProject builds the services again at start; the suites run prebuilt binaries.
var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var operations = builder.AddProject<Projects.Umbrine_Operator>("operator", launchProfileName: null);
var worker = builder.AddProject<Projects.Umbrine_Worker>("worker", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);
#pragma warning restore CS0618

UmbrineTopology.Configure(builder, AppHostProfile.EndToEnd, server, migrator, worker, operations);
server.WithEnvironment("Inference__DeterministicTestClient", "true");

// Every fixture-backed journey seeds its own organization with the shared review owner account.
server.WithEnvironment("Access__WriteLimits__OrganizationChangesPerAccount", "1000");
BrowserReview.Configure(builder);

DisposableAppHost.ConfigureCleanup(builder);
await builder.Build().RunAsync();
