using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting;

public static class CustomerDataProtection
{
    public static IServiceCollection AddInvitationEmailProtection(
        this IServiceCollection services
    ) => services.AddSingleton<IInvitationEmailProtector, InvitationEmailProtector>();

    public static void Configure(IHostApplicationBuilder builder, bool generatingOpenApi = false)
    {
        builder.Services.AddInvitationEmailProtection();
        HostDataProtection.Configure(
            builder,
            "Umbrine.Customer",
            "customer-keys",
            generatingOpenApi
        );
    }
}
