using System.Reflection;
using Umbrine.Access;
using Umbrine.Hosting;
using Umbrine.Inference.Allowance;
using Umbrine.ServiceDefaults;

namespace Umbrine.Workforce;

public partial class OperatorProgram
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var generatingOpenApi =
            Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
        builder.Services.AddOpenApi();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.RespectRequiredConstructorParameters = true;
            options.SerializerOptions.RespectNullableAnnotations = true;
        });
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<OperationsExceptionHandler>();
        var connection = generatingOpenApi
            ? string.Empty
            : builder.Configuration.GetConnectionString("Operator")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:Operator.");
        builder.Services.AddAccessOperations(connection);
        builder.Services.AddAllowanceAdministration(connection);
        StaffAuthentication.Configure(builder, generatingOpenApi);
        HostDataProtection.Configure(
            builder,
            "Umbrine.Operator",
            "operator-keys",
            generatingOpenApi
        );
        if (!generatingOpenApi)
        {
            builder.AddServiceDefaults();
            builder.AddNpgsqlDataSource("Operator");
        }

        var app = builder.Build();
        app.UseExceptionHandler(
            new ExceptionHandlerOptions
            {
                SuppressDiagnosticsCallback = context =>
                    context.HttpContext.Response.StatusCode < 500,
            }
        );
        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        OperationsEndpoints.Map(app);
        if (!generatingOpenApi)
            app.MapDefaultEndpoints();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapGet(
                    "/api/development/browser-environment",
                    (IConfiguration configuration) =>
                        new
                        {
                            Profile = configuration["BrowserReview:Environment"],
                            Host = "operator",
                        }
                )
                .ExcludeFromDescription();
        }

        await app.RunAsync();
    }
}
