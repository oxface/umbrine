using System.Threading.RateLimiting;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Server.Testing;

namespace Umbrine.Server.Inference;

internal static class InferenceRegistration
{
    /// <summary>
    /// Marks provider-generating endpoints. Admission itself is the chained global limiter in
    /// <see cref="InferenceAdmission"/>, which only applies to endpoints carrying this policy.
    /// </summary>
    internal const string ConcurrencyPolicy = "inference-concurrency";

    internal static void AddCustomerInference(
        this WebApplicationBuilder builder,
        string connectionString
    )
    {
        builder
            .Services.AddOptions<InferenceConcurrencyLimits>()
            .BindConfiguration(InferenceConcurrencyLimits.SectionName)
            .ValidateOnStart();
        builder.Services.AddSingleton<IValidateOptions<InferenceConcurrencyLimits>>(
            new InferenceConcurrencyLimitsValidator(connectionString)
        );
        builder.Services.AddSingleton<InferenceAdmission>();
        builder.Services.AddRateLimiter(options =>
        {
            options.AddPolicy<string>(ConcurrencyPolicy, _ =>
                RateLimitPartition.GetNoLimiter("inference")
            );
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
                await Results
                    .Problem(
                        statusCode: StatusCodes.Status429TooManyRequests,
                        title: "inference.concurrent-request-limit",
                        type: "urn:umbrine:problem:inference.concurrent-request-limit",
                        extensions: context.Lease.TryGetMetadata(
                            InferenceAdmission.RejectedScope,
                            out var scope
                        )
                            ? new Dictionary<string, object?> { ["scope"] = scope.Code() }
                            : null
                    )
                    .ExecuteAsync(context.HttpContext);
        });
        builder
            .Services.AddOptions<RateLimiterOptions>()
            .Configure<InferenceAdmission>(
                (options, admission) => options.GlobalLimiter = admission.Limiter
            );

        builder.Services.Configure<InferenceClientOptions>(
            builder.Configuration.GetSection("Inference")
        );
        builder.Services.AddDbContext<InferenceUsageDbContext>(options =>
            options.UseNpgsql(connectionString, pg =>
                pg.MigrationsHistoryTable("__migrations", "inference")
            )
        );
        builder.Services.AddAuditSaveGuard<InferenceUsageDbContext>();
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
