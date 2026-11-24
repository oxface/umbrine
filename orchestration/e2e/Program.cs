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

DisposableAppHost.ConfigureCleanup(builder);
await builder.Build().RunAsync();
