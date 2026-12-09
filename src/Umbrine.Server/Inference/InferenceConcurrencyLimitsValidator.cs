using Microsoft.Extensions.Options;
using Npgsql;

namespace Umbrine.Server.Inference;

/// <summary>Startup validation for <see cref="InferenceConcurrencyLimits"/>.</summary>
/// <param name="connectionString">The Customer connection string; empty when none is configured.</param>
internal sealed class InferenceConcurrencyLimitsValidator(string connectionString)
    : IValidateOptions<InferenceConcurrencyLimits>
{
    public ValidateOptionsResult Validate(string? name, InferenceConcurrencyLimits options)
    {
        List<string> failures = [];
        Positive(failures, nameof(options.PerUser), options.PerUser);
        Positive(failures, nameof(options.PerOrganization), options.PerOrganization);
        Positive(failures, nameof(options.PerServer), options.PerServer);

        if (options.PerServer > 0 && MaximumPoolSize() is { } pool && options.PerServer > pool / 2)
            failures.Add(
                $"{InferenceConcurrencyLimits.SectionName}:{nameof(options.PerServer)} must not exceed half the Customer maximum pool size ({pool})."
            );

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void Positive(List<string> failures, string property, int value)
    {
        if (value < 1)
            failures.Add($"{InferenceConcurrencyLimits.SectionName}:{property} must be positive.");
    }

    private int? MaximumPoolSize() =>
        connectionString.Length > 0
        && new NpgsqlConnectionStringBuilder(connectionString) is { Pooling: true } connection
            ? connection.MaxPoolSize
            : null;
}
