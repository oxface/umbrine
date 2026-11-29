using Microsoft.Extensions.DependencyInjection;

namespace Umbrine.Inference.Allowance;

public static class OrganizationInferenceAllowanceRegistration
{
    /// <summary>Adds the customer allowance reader and opt-out writer to an existing inference persistence registration.</summary>
    public static IServiceCollection AddOrganizationInferenceAllowance(
        this IServiceCollection services
    )
    {
        services.AddScoped<IOrganizationInferenceAllowance, OrganizationInferenceAllowance>();
        return services;
    }
}
