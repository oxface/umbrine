using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "24000-24999";

var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var operations = builder.AddProject<Projects.Umbrine_Operator>("operator", launchProfileName: null);
var worker = builder.AddProject<Projects.Umbrine_Worker>("worker", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);

InferenceDevelopment.ConfigureLocal(builder, server);
UmbrineTopology.Configure(builder, AppHostProfile.Local, server, migrator, worker, operations);
await builder.Build().RunAsync();
