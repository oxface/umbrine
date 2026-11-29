using Microsoft.EntityFrameworkCore;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Server.Testing;

namespace Umbrine.Server.Inference;

internal static class InferenceRegistration
{
    internal static void AddCustomerInference(
        this WebApplicationBuilder builder,
        string connectionString
    )
    {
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
