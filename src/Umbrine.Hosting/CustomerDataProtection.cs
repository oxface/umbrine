using Microsoft.Extensions.Hosting;

namespace Umbrine.Hosting;

/// <summary>
/// The customer web ring protects the customer Server's cookies, antiforgery tokens and
/// server-side session payloads. Only the customer Server configures it; the invitation Worker
/// holds <see cref="InvitationProtection"/> alone.
/// </summary>
public static class CustomerDataProtection
{
    public static void Configure(IHostApplicationBuilder builder, bool generatingOpenApi = false) =>
        HostDataProtection.Configure(
            builder,
            "Umbrine.Customer",
            "customer-keys",
            generatingOpenApi
        );
}
