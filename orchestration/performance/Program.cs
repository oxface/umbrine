using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "28000-28999";
#pragma warning disable CS0618 // AddDotnetProject builds the services again at start; the suites run prebuilt binaries.
var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);
#pragma warning restore CS0618
PerformanceTopology.Configure(builder, server, migrator);
DisposableAppHost.ConfigureCleanup(builder);
await builder.Build().RunAsync();
