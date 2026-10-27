using Umbrine.Orchestration;

var builder = DistributedApplication.CreateBuilder(args);
var server = builder.AddProject<Projects.Umbrine_Server>("server", launchProfileName: null);
var migrator = builder.AddProject<Projects.Umbrine_Migrator>("migrator", launchProfileName: null);

UmbrineTopology.Configure(builder, AppHostProfile.EndToEnd, server, migrator);
await builder.Build().RunAsync();
