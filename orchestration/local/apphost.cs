#!/usr/bin/env -S dotnet --
#:sdk Aspire.AppHost.Sdk@13.6.4
#:property AspireUseCliBundle=true
#:property ManagePackageVersionsCentrally=false
#:property UserSecretsId=umbrine-local-apphost
#:package Aspire.Hosting.PostgreSQL@13.6.4
#:package Aspire.Hosting.Keycloak@13.6.4-preview.1.26523.11
#:package Aspire.Hosting.Azure.Storage@13.6.4
#:package Aspire.Hosting.JavaScript@13.6.4

#:include ../shared/UmbrineTopology.cs

var builder = DistributedApplication.CreateBuilder(args);
UmbrineTopology.Configure(builder, e2e: false);
await builder.Build().RunAsync();
