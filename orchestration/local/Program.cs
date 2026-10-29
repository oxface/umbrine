using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var worker = builder.AddProject<Projects.Umbrine_Worker>("worker", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);

FoundryDevelopment.ConfigureLocal(builder, server);
UmbrineTopology.Configure(builder, AppHostProfile.Local, server, migrator, worker);
await builder.Build().RunAsync();
