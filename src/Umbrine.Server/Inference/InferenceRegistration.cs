using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Foundry;
using Umbrine.Server.Testing;

namespace Umbrine.Server.Inference;

internal static class InferenceRegistration
{
    internal static void AddCustomerInference(
        this WebApplicationBuilder builder,
        string connectionString
    )
    {
        builder.Services.Configure<FoundryOptions>(builder.Configuration.GetSection("Foundry"));
        builder.Services.AddDbContext<InferenceUsageDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                pg => pg.MigrationsHistoryTable("__migrations", "inference")
            )
        );
        builder.Services.AddScoped<IInferenceAllowance, InferenceAllowance>();
        if (builder.Configuration.GetValue<bool>("Inference:DeterministicTestClient"))
        {
            if (!builder.Environment.IsDevelopment())
                throw new InvalidOperationException(
                    "The deterministic inference client is restricted to Development test hosts."
                );
            builder.Services.AddSingleton<
                ICriterionChatClientFactory,
                DeterministicCriterionClient
            >();
            builder.Services.AddSingleton<IInferenceAllowance, DeterministicInferenceAllowance>();
        }
        else
        {
            builder.Services.AddSingleton<
                ICriterionChatClientFactory,
                CriterionChatClientFactory
            >();
        }
    }
}
