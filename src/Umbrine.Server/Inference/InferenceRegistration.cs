using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Server.Testing;

namespace Umbrine.Server.Inference;

internal static class InferenceRegistration
{
    internal const string ConcurrencyPolicy = "inference-concurrency";

    internal static void AddCustomerInference(
        this WebApplicationBuilder builder,
        string connectionString
    )
    {
        var maxConcurrentRequests =
            builder.Configuration.GetValue<int?>("Inference:MaxConcurrentRequests") ?? 8;
        if (maxConcurrentRequests < 1)
            throw new InvalidOperationException(
                "Inference:MaxConcurrentRequests must be positive."
            );

        if (
            connectionString.Length > 0
            && new NpgsqlConnectionStringBuilder(connectionString) is { Pooling: true } connection
            && maxConcurrentRequests > connection.MaxPoolSize / 2
        )
            throw new InvalidOperationException(
                "Inference:MaxConcurrentRequests must not exceed half the Customer maximum pool size."
            );

        builder.Services.AddRateLimiter(options =>
        {
            options.AddConcurrencyLimiter(
                ConcurrencyPolicy,
                limits =>
                {
                    limits.PermitLimit = maxConcurrentRequests;
                    limits.QueueLimit = 0;
                }
            );
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
                await Results
                    .Problem(
                        statusCode: StatusCodes.Status429TooManyRequests,
                        title: "inference.concurrent-request-limit",
                        type: "urn:umbrine:problem:inference.concurrent-request-limit"
                    )
                    .ExecuteAsync(context.HttpContext);
        });

        builder.Services.Configure<InferenceClientOptions>(
            builder.Configuration.GetSection("Inference")
        );
        builder.Services.AddDbContext<InferenceUsageDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                pg => pg.MigrationsHistoryTable("__migrations", "inference")
            )
        );
        builder.Services.AddScoped<IInferenceAllowance, InferenceAllowance>();
        builder.Services.AddOrganizationInferenceAllowance();
        builder.Services.AddScoped<CustomerInferenceAllowance>();
        if (builder.Configuration.GetValue<bool>("Inference:DeterministicTestClient"))
        {
            if (!builder.Environment.IsDevelopment())
                throw new InvalidOperationException(
                    "The deterministic inference client is restricted to Development test hosts."
                );
            builder.Services.AddSingleton<IInferenceChatClients, DeterministicInferenceClients>();
        }
        else
        {
            builder.Services.AddSingleton<IInferenceChatClients, CustomerInferenceChatClients>();
        }
    }
}
