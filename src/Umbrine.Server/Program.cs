using System.Reflection;
using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Hosting;
using Umbrine.Personnel.Contracts;
using Umbrine.Server;
using Umbrine.Server.Endpoints;
using Umbrine.Server.Endpoints.Access;
using Umbrine.Server.Endpoints.Growth;
using Umbrine.Server.Endpoints.Handbook;
using Umbrine.Server.Endpoints.Hiring;
using Umbrine.Server.Endpoints.Personnel;
using Umbrine.Server.Endpoints.Projects;
using Umbrine.Server.Endpoints.TimeReporting;
using Umbrine.Server.Http;
using Umbrine.Server.Inference;
using Umbrine.Server.Notifications;
using Umbrine.Server.Testing;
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
    builder.AddServiceDefaults(context =>
        !context.Request.Path.StartsWithSegments("/api/invitations")
    );

builder.Services.AddProblemDetails();

var customerConnection = generatingOpenApi
    ? string.Empty
    : builder.Configuration.GetConnectionString("Customer")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Customer.");
builder.Services.AddAccessHttp(customerConnection);
InvitationProtection.Configure(builder, generatingOpenApi);
builder.Services.AddPersonnelHttp(customerConnection);
builder.Services.AddHiringHttp(customerConnection);
builder.Services.AddHandbookHttp(customerConnection);
builder.Services.AddGrowthHttp(customerConnection);
builder.Services.AddProjectsHttp(customerConnection);
builder.Services.AddTimeReportingHttp(customerConnection);
builder.Services.AddScoped<IAbsenceReportingSink, AbsenceReportingBridge>();
builder.Services.AddExceptionHandler<RequestExceptionHandler>();
builder.Services.AddScoped<WorkflowNotices>();
builder.AddCustomerInference(customerConnection);

if (!generatingOpenApi)
{
    builder.AddNpgsqlDataSource("Customer");
    ReviewReminderEmailOptions.Configure(builder);
}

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
app.UseRateLimiter();

var organizationEndpoints = app.MapAccessEndpoints();
PersonnelEndpoints.Map(organizationEndpoints);
HiringEndpoints.Map(organizationEndpoints);
HandbookEndpoints.Map(organizationEndpoints);
GrowthEndpoints.Map(organizationEndpoints);
EmployeeEndpoints.Map(organizationEndpoints);
ProjectsEndpoints.Map(organizationEndpoints);
TimeReportingEndpoints.Map(organizationEndpoints);
app.MapBrowserReviewEnvironment();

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
