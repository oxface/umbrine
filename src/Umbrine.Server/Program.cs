using System.Reflection;
using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Access;
using Umbrine.Personnel;
using Umbrine.Server;
using Umbrine.Server.Endpoints.Access;
using Umbrine.Server.Endpoints.Personnel;
using Umbrine.Server.Http;
using Umbrine.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Native build-time OpenAPI runs this entry point with a mock server, without runtime secrets.
var generatingOpenApi = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
});

if (!generatingOpenApi)
    builder.AddServiceDefaults();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AccessExceptionHandler>();
builder.Services.AddExceptionHandler<PersonnelExceptionHandler>();
builder.Services.AddExceptionHandler<RequestExceptionHandler>();

var customerConnection = generatingOpenApi
    ? string.Empty
    : builder.Configuration.GetConnectionString("Customer")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Customer.");
builder.Services.AddAccessModule(customerConnection);
builder.Services.AddPersonnelModule(customerConnection);

if (!generatingOpenApi)
    builder.AddNpgsqlDataSource("Customer");

Authentication.AddIdentity(builder, generatingOpenApi);

var app = builder.Build();
app.UseExceptionHandler(
    new ExceptionHandlerOptions
    {
        // Expected refusals are responses; unexpected failures must retain native diagnostics.
        SuppressDiagnosticsCallback = context => context.HttpContext.Response.StatusCode < 500,
    }
);
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpActorContext();
app.UseHttpTenantContext();

var organizationEndpoints = app.MapAccessEndpoints();
PersonnelEndpoints.Map(organizationEndpoints);

if (!generatingOpenApi)
    app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous().AllowTenantless();

app.Map("/api/{**path}", () => Results.NotFound())
    .AllowAnonymous()
    .AllowTenantless()
    .ExcludeFromDescription();

await app.RunAsync();

public partial class Program { }
