using System.Reflection;
using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Access;
using Umbrine.Access.Contracts;
using Umbrine.Server;
using Umbrine.Server.Endpoints.Access;
using Umbrine.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Native build-time OpenAPI runs this entry point with a mock server, without runtime secrets.
var generatingOpenApi = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.RespectRequiredConstructorParameters = true
);

if (!generatingOpenApi)
    builder.AddServiceDefaults();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AccessExceptionHandler>();

var accessConnection = new Npgsql.NpgsqlConnectionStringBuilder(
    (
        generatingOpenApi
            ? string.Empty
            : builder.Configuration.GetConnectionString("Access")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:Access.")
    )
);

if (builder.Configuration["Runtime:AccessPassword"] is { Length: > 0 } password)
    accessConnection.Password = password;

builder.Services.AddAccessModule(accessConnection.ConnectionString);

if (!generatingOpenApi)
{
    // One shared native readiness check for this runtime connection/credential, not a schema query per module.
    builder.AddNpgsqlDataSource(
        "Access",
        settings => settings.ConnectionString = accessConnection.ConnectionString
    );
}

Authentication.AddIdentity(builder, generatingOpenApi);

var app = builder.Build();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpActorContext();
app.UseHttpTenantContext();

app.MapAccessEndpoints();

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

internal sealed class AccessExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var (status, title) = exception switch
        {
            AccessDeniedException or HttpTenantResolutionException or TenantRequiredException => (
                StatusCodes.Status403Forbidden,
                "You do not have access to this organization or operation."
            ),
            HttpActorResolutionException => (
                StatusCodes.Status403Forbidden,
                "Your account could not be resolved."
            ),
            OrganizationSlugUnavailableException => (
                StatusCodes.Status409Conflict,
                "This organization address is already in use. Choose another."
            ),
            AccessConflictException => (
                StatusCodes.Status409Conflict,
                "This record changed. Refresh before trying again."
            ),
            AccessValidationException validation => (
                StatusCodes.Status422UnprocessableEntity,
                validation.Message
            ),
            AntiforgeryValidationException => (
                StatusCodes.Status400BadRequest,
                "Refresh this page before trying again."
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "The operation could not be completed."
            ),
        };
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = exception,
                ProblemDetails = new() { Status = status, Title = title },
            }
        );
    }
}
